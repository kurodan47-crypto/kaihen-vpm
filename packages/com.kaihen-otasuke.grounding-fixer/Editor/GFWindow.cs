// Avatar Grounding Fixer: window
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GroundingFixer
{
    public class GFWindow : EditorWindow
    {
        // Fill in when the store pages exist. Empty = the button is hidden.
        public const string Version = "1.1.2";

        GameObject avatar;
        List<DiagItem> items;
        Measure measure;
        bool showOk, duplicateFirst = true;
        Vector2 scroll;
        GUIStyle wrap, head;

        [MenuItem("Tools/Avatar Grounding Fixer")]
        static void Open()
        {
            var w = GetWindow<GFWindow>("Avatar Grounding Fixer");
            w.minSize = new Vector2(440, 400);
            w.PickDefault();
            w.Diagnose();
        }

        void PickDefault()
        {
            var sel = Selection.activeGameObject;
            if (sel != null)
                for (var t = sel.transform; t != null; t = t.parent)
                    if (GFDiagnosis.Descriptor(t.gameObject) != null) { avatar = t.gameObject; return; }
            avatar = GFDiagnosis.AvatarsInScenes().FirstOrDefault() ?? sel;
        }

        void Diagnose()
        {
            items = avatar == null ? null : GFDiagnosis.Run(avatar, out measure);
            Repaint();
        }

        void OnGUI()
        {
            if (wrap == null)
            {
                wrap = new GUIStyle(EditorStyles.label) { wordWrap = true, richText = false };
                head = new GUIStyle(EditorStyles.boldLabel) { wordWrap = true };
            }
            if (L.DrawSwitch() && avatar != null) Diagnose();

            var next = (GameObject)EditorGUILayout.ObjectField(L.T("Avatar"), avatar, typeof(GameObject), true);
            if (next != avatar) { avatar = next; Diagnose(); }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(L.T("Diagnose"), GUILayout.Height(26))) { if (avatar == null) PickDefault(); Diagnose(); }
                if (items != null && GUILayout.Button(L.T("Copy results"), GUILayout.Height(26), GUILayout.Width(110)))
                {
                    EditorGUIUtility.systemCopyBuffer = GFDiagnosis.ToText(items, avatar);
                    ShowNotification(new GUIContent(L.T("Copied")));
                }
            }
            if (avatar == null || items == null)
            {
                EditorGUILayout.HelpBox(L.T("Put your avatar in the scene and drag it into the Avatar field (or select it and press Diagnose)."), MessageType.Info);
                return;
            }

            if (!GFFixes.IsPro) Links.UpgradeBox(items.Where(i => i.fix != FixKind.None && i.level != Level.OK).Select(i => i.fix).Distinct().Count());
            int err = items.Count(i => i.level == Level.Error), warn = items.Count(i => i.level == Level.Warn), info = items.Count(i => i.level == Level.Info);
            EditorGUILayout.HelpBox(err > 0 || warn > 0 ? L.F("{0} to fix, {1} warning(s)", err, warn)
                : info > 0 ? L.F("No big grounding problems. {0} small note(s) below.", info) : L.T("No grounding problems found."),
                err > 0 ? MessageType.Error : warn > 0 ? MessageType.Warning : MessageType.Info);

            bool pro = GFFixes.IsPro;
            var fixes = items.Where(i => i.fix != FixKind.None && i.level != Level.OK).Select(i => i.fix).Distinct().ToArray();
            if (fixes.Length > 0)
            {
                if (pro)
                {
                    duplicateFirst = EditorGUILayout.ToggleLeft(L.T("Duplicate the avatar first (the copy is fixed, the original is hidden)"), duplicateFirst);
                    if (GUILayout.Button(L.F("Fix all ({0}) - one Ctrl+Z undoes everything", fixes.Length), GUILayout.Height(28))) RunFix(fixes);
                }
            }
            showOk = EditorGUILayout.ToggleLeft(L.F("Show OK items too ({0})", items.Count(i => i.level == Level.OK)), showOk);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var i in items)
            {
                if (i.level == Level.OK && !showOk) continue;
                DrawItem(i, pro);
            }
            EditorGUILayout.Space(6);
            GUILayout.Label(L.T("\"(guess)\" = a common cause from community reports, not stated in VRChat's documentation. Always test in VRChat after uploading."), EditorStyles.wordWrappedMiniLabel);
            Links.OtherTools();
            EditorGUILayout.EndScrollView();
        }

        void RunFix(FixKind[] kinds)
        {
            if (GFFixes.Apply == null) return;
            var result = GFFixes.Apply(avatar, kinds, duplicateFirst);
            if (result != null) avatar = result;
            Diagnose();
            GUIUtility.ExitGUI();
        }

        void DrawItem(DiagItem i, bool pro)
        {
            var color = i.level == Level.Error ? new Color(1f, .45f, .45f) : i.level == Level.Warn ? new Color(1f, .8f, .3f) : i.level == Level.Info ? new Color(.5f, .75f, 1f) : new Color(.5f, .9f, .5f);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                var old = GUI.color; GUI.color = color;
                GUILayout.Label(L.F("[{0}] {1}", GFDiagnosis.LevelText(i.level), L.T(i.category)) + (i.guess ? L.T(" (guess)") : ""), EditorStyles.miniBoldLabel);
                GUI.color = old;
                GUILayout.Label(i.title, head);
                if (i.level == Level.OK) return;
                if (!string.IsNullOrEmpty(i.why)) GUILayout.Label(L.T("Why: ") + i.why, wrap);
                if (!string.IsNullOrEmpty(i.howTo)) GUILayout.Label(L.T("How to fix: ") + i.howTo, wrap);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (i.target != null && GUILayout.Button(L.T("Select"), GUILayout.Width(70)))
                    {
                        Selection.activeObject = i.target;
                        EditorGUIUtility.PingObject(i.target);
                    }
                    Links.LearnMore(i.slug);
                    if (i.fix != FixKind.None)
                        using (new EditorGUI.DisabledScope(!pro))
                            if (GUILayout.Button(GFFixes.Label(i.fix) + (pro ? "" : L.T(" (Pro)"))) && pro) RunFix(new[] { i.fix });
                }
            }
        }
    }
}
