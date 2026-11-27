// Parameter Bit Saver: window (Tools > Parameter Bit Saver)
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ParameterBitSaver
{
    public class PBSWindow : EditorWindow
    {
        public const string Version = "1.0.2";

        GameObject avatar;
        ScanResult scan;
        bool onlyMarked, showUnsynced, stale;
        Vector2 scroll;
        GUIStyle wrap, head, big, cell;

        [MenuItem("Tools/Parameter Bit Saver")]
        static void Open()
        {
            var w = GetWindow<PBSWindow>("Parameter Bit Saver");
            w.minSize = new Vector2(560, 420);
            w.PickDefault();
            w.Analyze();
        }

        void OnEnable() { Undo.undoRedoPerformed += OnUndo; }
        void OnDisable() { Undo.undoRedoPerformed -= OnUndo; }
        void OnUndo() { if (scan != null) { stale = true; Repaint(); } }

        void PickDefault()
        {
            var sel = Selection.activeGameObject;
            if (sel != null)
                for (var t = sel.transform; t != null; t = t.parent)
                    if (PBSScan.IsAvatarRoot(t.gameObject)) { avatar = t.gameObject; return; }
            avatar = PBSScan.AvatarsInScenes().FirstOrDefault() ?? sel;
        }

        void Analyze()
        {
            stale = false;
            scan = avatar == null ? null : PBSScan.Scan(avatar);
            Repaint();
        }

        internal static string MarkName(Mark m)
        {
            switch (m)
            {
                case Mark.Unused: return L.T("1 Unused");
                case Mark.Duplicate: return L.T("2 Duplicate");
                case Mark.Empty: return L.T("3 Empty name");
                case Mark.Guess: return L.T("4 Guess");
            }
            return "";
        }

        internal static string Reason(Row r)
        {
            switch (r.mark)
            {
                case Mark.Unused: return L.T("Not used by any animator, menu or component of this avatar.");
                case Mark.Duplicate: return L.T("The same name is already in Expression Parameters. This extra entry is removed.");
                case Mark.Empty: return L.T("An entry with no name (often the blank slot left when a parameter was added in the SDK). It is removed.");
            }
            switch (r.reason)
            {
                case "local": return L.T("Set by a Contact / PhysBone. Every viewer's PC calculates it by itself, so it often does not need to be synced (guess). Not changed automatically.");
                case "builtin": return L.T("VRChat sets this parameter by itself, so it does not need to be in your parameter list (guess). Not changed automatically.");
                case "editoronly": return L.T("Used only by objects tagged EditorOnly, which are removed at upload (guess). Not changed automatically.");
                case "dup-differs": return L.T("Same name as an earlier entry but a different type or sync setting. Check which one you need. Not changed automatically.");
            }
            return "";
        }

        static Color MarkColor(Mark m)
        {
            switch (m)
            {
                case Mark.Unused: case Mark.Duplicate: case Mark.Empty: return new Color(1f, .62f, .35f);
                case Mark.Guess: return new Color(.55f, .75f, 1f);
            }
            return Color.white;
        }

        void OnGUI()
        {
            if (wrap == null)
            {
                wrap = new GUIStyle(EditorStyles.label) { wordWrap = true, richText = false };
                head = new GUIStyle(EditorStyles.boldLabel) { wordWrap = true };
                big = new GUIStyle(EditorStyles.boldLabel) { fontSize = 15, wordWrap = true };
                cell = new GUIStyle(EditorStyles.miniLabel) { wordWrap = true, richText = false };
            }
            if (L.DrawSwitch() && avatar != null) Analyze();

            var next = (GameObject)EditorGUILayout.ObjectField(L.T("Avatar"), avatar, typeof(GameObject), true);
            if (next != avatar) { avatar = next; Analyze(); }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(L.T("Analyze"), GUILayout.Height(28))) { if (avatar == null) PickDefault(); Analyze(); }
                if (scan != null && scan.hasDescriptor && GUILayout.Button(L.T("Copy results"), GUILayout.Height(28), GUILayout.Width(110)))
                {
                    EditorGUIUtility.systemCopyBuffer = ToText(scan);
                    ShowNotification(new GUIContent(L.T("Copied")));
                }
            }
            if (scan == null)
            {
                EditorGUILayout.HelpBox(L.T("Put your avatar in the scene and drag it into the Avatar field (or select it and press Analyze)."), MessageType.Info);
                return;
            }
            if (scan.root == null) { scan = null; return; }
            if (!scan.hasDescriptor)
            {
                EditorGUILayout.HelpBox(L.T("This object has no VRC Avatar Descriptor. Pick the avatar root."), MessageType.Warning);
                return;
            }
            if (stale) EditorGUILayout.HelpBox(L.T("Something was changed or undone. Press Analyze again to update the list."), MessageType.Warning);

            if (!PBSFixes.IsPro) Links.UpgradeBox(scan.Fixable.Count());

            // Summary
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                var old = GUI.color;
                GUI.color = scan.Total > PBSScan.Limit ? new Color(1f, .45f, .45f) : scan.Total > 230 ? new Color(1f, .85f, .35f) : new Color(.55f, .9f, .6f);
                GUILayout.Label(L.F("Synced parameters: {0} / {1} bit (left {2})", scan.Total, PBSScan.Limit, PBSScan.Limit - scan.Total), big);
                GUI.color = old;
                if (scan.Total > PBSScan.Limit) GUILayout.Label(L.F("Over the limit by {0} bit. The avatar cannot be uploaded like this.", scan.Total - PBSScan.Limit), head);
                GUILayout.Label(scan.builtBits.HasValue
                    ? L.F("Counted after the upload build (NDMF: Modular Avatar etc.). Expression Parameters {0} / Modular Avatar {1} / other tools {2}. VRCFury is not included.", scan.baseBits, scan.maBits, scan.Other)
                    : L.F("Expression Parameters {0} / Modular Avatar {1}. Parameters other tools add at upload are not included.", scan.baseBits, scan.maBits), wrap);
                if (!string.IsNullOrEmpty(scan.buildError)) GUILayout.Label(L.T("Could not build a copy for counting, so the count is before the build: ") + scan.buildError, wrap);
                if (!scan.customExpressions && scan.ep != null) GUILayout.Label(L.T("\"Expressions\" is not customized on the Avatar Descriptor, so VRChat does not use its Expression Parameters file."), wrap);
            }

            // 1-click fix
            var fix = scan.Fixable.ToList();
            bool pro = PBSFixes.IsPro && PBSFixes.FixMarked != null;
            if (fix.Count > 0)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    var plan = L.F("{0} item(s) marked 1-3: {1} -> about {2} bit", fix.Count, scan.Total, scan.afterFixBits);
                    if (!pro)
                    {
                        GUILayout.Label(plan, wrap);
                    }
                    else
                    {
                        GUILayout.Label(plan, head);
                        using (new EditorGUI.DisabledScope(scan.isAsset || stale))
                            if (GUILayout.Button(L.T("Remove marks 1-3"), GUILayout.Height(26)))
                            {
                                if (Application.isBatchMode || EditorUtility.DisplayDialog("Parameter Bit Saver",
                                    L.F("Turn off sync of {0} unused parameter(s) and delete {1} duplicate / empty entr(ies)? Mark 4 (guess) is not changed. Ctrl+Z undoes it.",
                                        fix.Count(r => r.mark == Mark.Unused), fix.Count(r => r.mark != Mark.Unused)), L.T("Remove"), L.T("Cancel")))
                                {
                                    var msg = PBSFixes.FixMarked(scan);
                                    Analyze();
                                    ShowNotification(new GUIContent(msg));
                                }
                                GUIUtility.ExitGUI();
                            }
                        if (scan.isAsset) GUILayout.Label(L.T("Put the avatar in the scene to fix it."), wrap);
                    }
                }
            }
            else EditorGUILayout.HelpBox(L.T("Nothing to remove automatically. Check the items marked 4 (guess) yourself if you still need bits."), MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                onlyMarked = EditorGUILayout.ToggleLeft(L.F("Only marked ({0})", scan.rows.Count(r => r.mark != Mark.None)), onlyMarked, GUILayout.Width(200));
                showUnsynced = EditorGUILayout.ToggleLeft(L.F("Show not-synced too ({0})", scan.rows.Count(r => !r.synced)), showUnsynced);
            }

            // Table
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label(L.T("Mark"), EditorStyles.miniBoldLabel, GUILayout.Width(90));
                GUILayout.Label(L.T("Name"), EditorStyles.miniBoldLabel, GUILayout.Width(150));
                GUILayout.Label(L.T("Type"), EditorStyles.miniBoldLabel, GUILayout.Width(40));
                GUILayout.Label("bit", EditorStyles.miniBoldLabel, GUILayout.Width(26));
                GUILayout.Label(L.T("Sync"), EditorStyles.miniBoldLabel, GUILayout.Width(36));
                GUILayout.Label(L.T("Used by"), EditorStyles.miniBoldLabel);
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            var rows = scan.rows.Where(r => (showUnsynced || r.synced) && (!onlyMarked || r.mark != Mark.None))
                .OrderBy(r => r.mark == Mark.None ? 9 : (int)r.mark).ThenByDescending(r => r.bits).ThenBy(r => r.name).ToList();
            foreach (var r in rows) DrawRow(r);
            if (rows.Count == 0) GUILayout.Label(L.T("No parameters to show."), wrap);

            EditorGUILayout.Space(6);
            GUILayout.Label(L.T("Marks: 1 Unused = found nowhere on the avatar / 2 Duplicate = same name twice / 3 Empty name. The fix turns off sync of 1 and deletes 2 and 3. 4 Guess = probably does not need sync; never changed automatically."), EditorStyles.wordWrappedMiniLabel);
            GUILayout.Label(L.T("bool = 1 bit, int / float = 8 bit. The SDK's number at upload is final."), EditorStyles.wordWrappedMiniLabel);
            Links.OtherTools();
            EditorGUILayout.EndScrollView();
        }

        void DrawRow(Row r)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var old = GUI.color; GUI.color = MarkColor(r.mark);
                    GUILayout.Label(MarkName(r.mark), EditorStyles.miniBoldLabel, GUILayout.Width(90));
                    GUI.color = old;
                    GUILayout.Label(string.IsNullOrWhiteSpace(r.name) ? L.T("(empty)") : r.name, cell, GUILayout.Width(150));
                    GUILayout.Label(PBSScan.TypeName(r.type), cell, GUILayout.Width(40));
                    GUILayout.Label(r.bits.ToString(), cell, GUILayout.Width(26));
                    GUILayout.Label(r.synced ? L.T("On") : L.T("Off"), cell, GUILayout.Width(36));
                    GUILayout.Label(UsedText(r), cell);
                    var targets = Targets(r);
                    if (targets.Length > 0 && GUILayout.Button(L.T("Select"), EditorStyles.miniButton, GUILayout.Width(50)))
                    {
                        Selection.objects = targets;
                        EditorGUIUtility.PingObject(targets[0]);
                    }
                }
                if (r.mark != Mark.None) GUILayout.Label(Reason(r), EditorStyles.wordWrappedMiniLabel);
            }
        }

        static string UsedText(Row r)
        {
            if (r.fromBuild) return L.T("Added at upload by another tool");
            var used = r.usedBy.Count == 0 ? L.T("(nowhere)") : string.Join(L.Sep, r.usedBy.Select(L.T));
            return used + "   " + L.F("[defined in: {0}]", r.Source);
        }

        UnityEngine.Object[] Targets(Row r)
        {
            var l = new List<UnityEngine.Object>(r.usedObjs.Where(o => o != null));
            foreach (var d in r.defs)
            {
                if (d.kind == DefKind.MA && d.comp != null) l.Add(d.comp);
                if (d.kind == DefKind.EP && scan.ep != null) l.Add(scan.ep);
            }
            return l.Distinct().ToArray();
        }

        internal static string ToText(ScanResult s)
        {
            var b = new StringBuilder();
            b.AppendLine(L.F("# Parameter Bit Saver v{0} ({1:yyyy-MM-dd HH:mm}, Unity {2})", Version, System.DateTime.Now, Application.unityVersion));
            b.AppendLine(L.F("Avatar: {0} / {1} / {2} bit", s.root.name, s.Total, PBSScan.Limit));
            b.AppendLine(s.builtBits.HasValue
                ? L.F("Counted after the upload build (NDMF: Modular Avatar etc.). Expression Parameters {0} / Modular Avatar {1} / other tools {2}. VRCFury is not included.", s.baseBits, s.maBits, s.Other)
                : L.F("Expression Parameters {0} / Modular Avatar {1}. Parameters other tools add at upload are not included.", s.baseBits, s.maBits));
            if (s.Fixable.Any()) b.AppendLine(L.F("{0} item(s) marked 1-3: {1} -> about {2} bit", s.Fixable.Count(), s.Total, s.afterFixBits));
            b.AppendLine();
            foreach (var r in s.rows.OrderBy(r => r.mark == Mark.None ? 9 : (int)r.mark).ThenBy(r => r.name))
            {
                var mark = r.mark == Mark.None ? "-" : MarkName(r.mark);
                b.AppendLine($"[{mark}] {(string.IsNullOrWhiteSpace(r.name) ? L.T("(empty)") : r.name)} {PBSScan.TypeName(r.type)} {r.bits}bit {(r.synced ? L.T("On") : L.T("Off"))} : {UsedText(r)}");
                if (r.mark != Mark.None) b.AppendLine("    " + Reason(r));
            }
            return b.ToString();
        }
    }
}
