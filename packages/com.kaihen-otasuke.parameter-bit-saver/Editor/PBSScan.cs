// Parameter Bit Saver: counting synced parameters and finding where each one is used.
// VRChat SDK / Modular Avatar / NDMF types are looked up by name, so this compiles and runs without them.
// The total is counted the same way as Avatar Setup Doctor (KaihenOtasuke) v1.8.3:
//   NDMF installed -> a copy of the avatar is built like an upload and the SDK's CalcTotalCost() of the built
//   Expression Parameters is used; otherwise Expression Parameters + Modular Avatar Parameters (names counted once).
// Safety rule: a parameter is "unused" only when its name is found NOWHERE (animators, menus, any string field of any
// component on the avatar). Anything unclear is only marked as a guess and never changed automatically.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ParameterBitSaver
{
    internal enum Mark { None, Unused, Duplicate, Empty, Guess }
    internal enum DefKind { EP, MA }

    internal class Def
    {
        public DefKind kind;
        public Component comp;   // MA Parameters component (null for Expression Parameters)
        public int index;        // index in the parameters list
        public string name;      // name stored at that index (checked again before a fix)
    }

    internal class Row
    {
        public string name;
        public int type;          // 0 Int, 1 Float, 2 Bool
        public bool synced;
        public int bits;
        public bool fromBuild;    // only exists after the upload build (added by other tools)
        public readonly List<Def> defs = new List<Def>();
        public readonly SortedSet<string> usedBy = new SortedSet<string>(StringComparer.Ordinal);
        public readonly List<UnityEngine.Object> usedObjs = new List<UnityEngine.Object>();
        public bool strongUse;    // used by something that is uploaded (not only EditorOnly objects)
        public bool menuUse;      // set from a menu (needs sync)
        public bool localUse;     // Contact / PhysBone (computed on every client)
        public Mark mark;
        public string reason;     // shown for guesses
        public bool Fixable => mark == Mark.Unused || mark == Mark.Duplicate || mark == Mark.Empty;
        public string Source => string.Join(", ", defs.Select(d => d.kind == DefKind.EP ? "Expression Parameters" : "MA Parameters (" + d.comp.name + ")").Distinct());
    }

    internal class ScanResult
    {
        public GameObject root;
        public bool sdkFound, hasDescriptor, customExpressions, isAsset;
        public Component descriptor;
        public ScriptableObject ep;
        public int baseBits, maBits;     // before the build, counted like Avatar Setup Doctor
        public int? builtBits;           // after the upload build (NDMF), SDK CalcTotalCost
        public string buildError;
        public int afterFixBits = -1;    // after the 1-click fix (same counting as Total), -1 = not computed
        public readonly List<Row> rows = new List<Row>();
        public int Total => builtBits ?? baseBits + maBits;
        public int Other => builtBits.HasValue ? Math.Max(0, builtBits.Value - baseBits - maBits) : 0;
        public IEnumerable<Row> Fixable => rows.Where(r => r.Fixable);
    }

    internal static class PBSScan
    {
        public const int Limit = 256;

        static Type FindType(string full)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = null;
                try { t = a.GetType(full); } catch { }
                if (t != null) return t;
            }
            return null;
        }

        static Type descriptorType; static bool descriptorSearched;
        public static Type DescriptorType
        {
            get
            {
                if (!descriptorSearched) { descriptorSearched = true; descriptorType = FindType("VRC.SDK3.Avatars.Components.VRCAvatarDescriptor"); }
                return descriptorType;
            }
        }

        public static Component Descriptor(GameObject g) =>
            g == null ? null : g.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "VRCAvatarDescriptor");
        public static bool IsAvatarRoot(GameObject g) => Descriptor(g) != null;

        public static List<GameObject> AvatarsInScenes()
        {
            var list = new List<GameObject>();
            for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                foreach (var r in scene.GetRootGameObjects())
                    foreach (var t in r.GetComponentsInChildren<Transform>(true))
                        if (IsAvatarRoot(t.gameObject)) list.Add(t.gameObject);
            }
            return list;
        }

        public static bool UnderEditorOnly(Transform t, Transform root)
        {
            for (var c = t; c != null; c = c.parent)
            {
                if (c.CompareTag("EditorOnly")) return true;
                if (c == root) break;
            }
            return false;
        }

        public static int Cost(int type) => type == 2 ? 1 : 8;

        // Parameters VRChat sets by itself. Putting them in Expression Parameters does nothing useful.
        static readonly HashSet<string> BuiltIn = new HashSet<string>
        {
            "IsLocal", "PreviewMode", "Viseme", "Voice", "GestureLeft", "GestureRight", "GestureLeftWeight", "GestureRightWeight",
            "AngularY", "VelocityX", "VelocityY", "VelocityZ", "VelocityMagnitude", "Upright", "Grounded", "Seated", "AFK",
            "TrackingType", "VRMode", "MuteSelf", "InStation", "Earmuffs", "IsOnFriendsList", "AvatarVersion", "IsAnimatorEnabled",
            "ScaleModified", "ScaleFactor", "ScaleFactorInverse", "EyeHeightAsMeters", "EyeHeightAsPercent",
        };
        static readonly string[] PhysBoneSuffix = { "_IsGrabbed", "_IsPosed", "_Angle", "_Stretch", "_Squish" };
        static readonly string[] SdkDefault = { "VRCEmote", "VRCFaceBlendH", "VRCFaceBlendV" };

        // ---------------------------------------------------------------- counting
        public static ScanResult Scan(GameObject root, bool build = true)
        {
            var s = new ScanResult { root = root, sdkFound = DescriptorType != null, isAsset = root != null && EditorUtility.IsPersistent(root) };
            if (root == null) return s;
            s.descriptor = Descriptor(root);
            s.hasDescriptor = s.descriptor != null;
            if (!s.hasDescriptor) return s;

            var dso = new SerializedObject(s.descriptor);
            s.ep = dso.FindProperty("expressionParameters")?.objectReferenceValue as ScriptableObject;
            var custom = dso.FindProperty("customExpressions");
            s.customExpressions = custom == null || custom.boolValue;

            var byName = new Dictionary<string, Row>(StringComparer.Ordinal);
            var counted = new HashSet<string>(StringComparer.Ordinal);

            // Expression Parameters (VRChat ignores the file when customExpressions is off)
            if (s.ep != null && s.customExpressions)
            {
                var arr = new SerializedObject(s.ep).FindProperty("parameters");
                for (int i = 0; arr != null && i < arr.arraySize; i++)
                {
                    var el = arr.GetArrayElementAtIndex(i);
                    var name = el.FindPropertyRelative("name")?.stringValue ?? "";
                    var syncedProp = el.FindPropertyRelative("networkSynced");
                    bool synced = syncedProp == null || syncedProp.boolValue;
                    int vt = el.FindPropertyRelative("valueType")?.enumValueIndex ?? 0; // 0 Int, 1 Float, 2 Bool
                    var def = new Def { kind = DefKind.EP, index = i, name = name };
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        var r = new Row { name = name, type = vt, synced = synced, mark = Mark.Empty };
                        r.defs.Add(def); s.rows.Add(r);
                        continue;
                    }
                    if (byName.TryGetValue(name, out var first) && first.defs.Any(d => d.kind == DefKind.EP))
                    {
                        var r = new Row { name = name, type = vt, synced = synced, mark = Mark.Duplicate };
                        r.defs.Add(def); s.rows.Add(r);
                        // Different type or sync than the first entry: removing it could change behaviour, so only mark it.
                        if (vt != first.type || synced != first.synced) { r.mark = Mark.Guess; r.reason = "dup-differs"; }
                        continue;
                    }
                    var row = new Row { name = name, type = vt, synced = synced };
                    row.defs.Add(def); byName[name] = row; s.rows.Add(row);
                    if (synced && counted.Add(name)) s.baseBits += Cost(vt);
                }
            }

            // Modular Avatar Parameters (objects under EditorOnly are removed at upload, so they are skipped)
            var rt = root.transform;
            foreach (var c in root.GetComponentsInChildren<Component>(true).Where(c => c != null && c.GetType().Name == "ModularAvatarParameters" && !UnderEditorOnly(c.transform, rt)))
            {
                var arr = new SerializedObject(c).FindProperty("parameters");
                for (int i = 0; arr != null && i < arr.arraySize; i++)
                {
                    var el = arr.GetArrayElementAtIndex(i);
                    var name = el.FindPropertyRelative("nameOrPrefix")?.stringValue ?? "";
                    int sync = el.FindPropertyRelative("syncType")?.enumValueIndex ?? 0; // 0 NotSynced, 1 Int, 2 Float, 3 Bool
                    bool local = el.FindPropertyRelative("localOnly")?.boolValue ?? false;
                    if (sync == 0 || local || string.IsNullOrEmpty(name)) continue;
                    int vt = sync == 3 ? 2 : sync == 2 ? 1 : 0;
                    if (!byName.TryGetValue(name, out var row))
                    {
                        row = new Row { name = name, type = vt, synced = true };
                        byName[name] = row; s.rows.Add(row);
                    }
                    row.synced = true;
                    row.defs.Add(new Def { kind = DefKind.MA, comp = c, index = i, name = name });
                    if (counted.Add(name)) s.maBits += Cost(vt);
                    // Prefix and renamed parameters: the name used on the avatar is not the one written here. Never touch.
                    var remap = el.FindPropertyRelative("remapTo")?.stringValue ?? "";
                    if (el.FindPropertyRelative("isPrefix")?.boolValue == true) Use(row, "MA Parameters (prefix)", c, true, false, false);
                    else if (!string.IsNullOrEmpty(remap)) Use(row, "MA Parameters (renamed)", c, true, false, false);
                }
            }

            foreach (var r in s.rows) r.bits = r.synced ? Cost(r.type) : 0;

            // Where each parameter is used
            new UsageScan(s, byName).Run();

            // Marks
            foreach (var r in s.rows)
            {
                if (r.mark != Mark.None || !r.synced || r.fromBuild) continue;
                if (r.usedBy.Count == 0) { r.mark = Mark.Unused; continue; }
                if (!r.strongUse) { r.mark = Mark.Guess; r.reason = "editoronly"; }
                else if (BuiltIn.Contains(r.name)) { r.mark = Mark.Guess; r.reason = "builtin"; }
                else if (r.localUse && !r.menuUse) { r.mark = Mark.Guess; r.reason = "local"; }
            }

            if (build) s.builtBits = BuildCount(s, byName, false);
            // What the count becomes after the 1-click fix, counted the same way as Total
            if (!s.Fixable.Any()) s.afterFixBits = s.Total;
            else if (s.builtBits.HasValue) s.afterFixBits = BuildCount(s, byName, true) ?? s.Total;
            else s.afterFixBits = s.Total - s.rows.Where(r => r.mark == Mark.Unused).Sum(r => r.bits); // duplicates / empty names are not counted before the build
            return s;
        }

        // ---------------------------------------------------------------- the edits of the 1-click fix (marks 1-3 only)
        // Expression Parameters: (index, remove?) -- remove for duplicate / empty, sync off for unused. Highest index first.
        public static List<(Def d, bool remove)> EpEdits(ScanResult s) =>
            s.Fixable.SelectMany(r => r.defs.Where(d => d.kind == DefKind.EP).Select(d => (d, r.mark != Mark.Unused))).OrderByDescending(x => x.d.index).ToList();
        // MA Parameters entries to make "local only" (unused only)
        public static List<Def> MaEdits(ScanResult s) =>
            s.Fixable.Where(r => r.mark == Mark.Unused).SelectMany(r => r.defs.Where(d => d.kind == DefKind.MA && d.comp != null)).ToList();

        // Applies the edits to a SerializedObject of Expression Parameters. Entries whose name changed since the scan are skipped.
        public static (int off, int deleted) ApplyEp(SerializedObject so, List<(Def d, bool remove)> edits)
        {
            int off = 0, del = 0;
            var arr = so.FindProperty("parameters");
            if (arr == null) return (0, 0);
            foreach (var (d, remove) in edits)
            {
                if (d.index >= arr.arraySize) continue;
                var el = arr.GetArrayElementAtIndex(d.index);
                if ((el.FindPropertyRelative("name")?.stringValue ?? "") != d.name) continue;
                if (remove) { arr.DeleteArrayElementAtIndex(d.index); del++; continue; }
                var sync = el.FindPropertyRelative("networkSynced");
                if (sync == null || !sync.boolValue) continue;
                sync.boolValue = false; off++;
            }
            return (off, del);
        }

        // Makes one MA Parameters entry "local only". Returns false when it is not there any more.
        public static bool ApplyMa(SerializedObject so, Def d)
        {
            var arr = so.FindProperty("parameters");
            if (arr == null || d.index >= arr.arraySize) return false;
            var el = arr.GetArrayElementAtIndex(d.index);
            if ((el.FindPropertyRelative("nameOrPrefix")?.stringValue ?? "") != d.name) return false;
            var lo = el.FindPropertyRelative("localOnly");
            if (lo == null || lo.boolValue) return false;
            lo.boolValue = true;
            return true;
        }

        static Component Same(Component c, Transform root, Transform copyRoot)
        {
            var path = new List<int>();
            for (var t = c.transform; t != root; t = t.parent) { if (t == null) return null; path.Add(t.GetSiblingIndex()); }
            var cur = copyRoot;
            for (int i = path.Count - 1; i >= 0; i--) { if (path[i] >= cur.childCount) return null; cur = cur.GetChild(path[i]); }
            var src = c.gameObject.GetComponents<Component>(); var dst = cur.GetComponents<Component>();
            int k = Array.IndexOf(src, c);
            return k >= 0 && k < dst.Length && dst[k].GetType() == c.GetType() ? dst[k] : null;
        }

        static void Use(Row r, string label, UnityEngine.Object o, bool strong, bool menu, bool local)
        {
            r.usedBy.Add(strong ? label : label + " (EditorOnly)");
            if (o != null && !r.usedObjs.Contains(o)) r.usedObjs.Add(o);
            if (strong) { r.strongUse = true; if (menu) r.menuUse = true; if (local) r.localUse = true; }
        }

        class UsageScan
        {
            readonly ScanResult s;
            readonly Dictionary<string, Row> byName;
            readonly HashSet<(UnityEngine.Object, string)> seen = new HashSet<(UnityEngine.Object, string)>();

            public UsageScan(ScanResult s, Dictionary<string, Row> byName) { this.s = s; this.byName = byName; }

            void Hit(string name, string label, UnityEngine.Object o, bool strong, bool menu = false, bool local = false)
            {
                if (string.IsNullOrEmpty(name)) return;
                if (byName.TryGetValue(name, out var r)) Use(r, label, o, strong, menu, local);
                foreach (var d in s.rows.Where(x => x.mark != Mark.None && x.name == name)) Use(d, label, o, strong, menu, local);
            }

            public void Run()
            {
                var root = s.root.transform;
                var dso = new SerializedObject(s.descriptor);

                // Playable layers of the avatar
                bool anyDefault = dso.FindProperty("customizeAnimationLayers")?.boolValue == false;
                foreach (var listName in new[] { "baseAnimationLayers", "specialAnimationLayers" })
                {
                    var arr = dso.FindProperty(listName);
                    for (int i = 0; arr != null && i < arr.arraySize; i++)
                    {
                        var el = arr.GetArrayElementAtIndex(i);
                        var tp = el.FindPropertyRelative("type");
                        string label = tp != null && tp.enumValueIndex >= 0 && tp.enumValueIndex < tp.enumNames.Length ? tp.enumNames[tp.enumValueIndex] : "Animator";
                        if (el.FindPropertyRelative("isDefault")?.boolValue == true) anyDefault = true;
                        Controller(el.FindPropertyRelative("animatorController")?.objectReferenceValue as RuntimeAnimatorController, label, true);
                    }
                }
                // The SDK's default layers / menu use these.
                if (anyDefault || !s.customExpressions) foreach (var n in SdkDefault) Hit(n, "SDK default", null, true, true);

                // Expressions Menu of the avatar
                Menu(dso.FindProperty("expressionsMenu")?.objectReferenceValue, "Expressions Menu", true);

                // Every other component on the avatar: animators / menus it points to, and any text field equal to a parameter name
                foreach (var c in s.root.GetComponentsInChildren<Component>(true))
                {
                    if (c == null || c == s.descriptor || c is Transform || c is Renderer || c is MeshFilter || c is ParticleSystem || c is Cloth) continue;
                    var tn = c.GetType().Name;
                    if (tn == "ModularAvatarParameters") continue; // that is where parameters are defined, not used
                    bool strong = !UnderEditorOnly(c.transform, root);
                    var label = Label(c);
                    if (tn == "VRCPhysBone")
                    {
                        var p = new SerializedObject(c).FindProperty("parameter")?.stringValue;
                        if (!string.IsNullOrEmpty(p)) foreach (var suf in PhysBoneSuffix) Hit(p + suf, label, c, strong, false, true);
                    }
                    Strings(c, label, strong, tn == "VRCContactReceiver", tn == "ModularAvatarMenuItem");
                }
            }

            static string Label(Component c)
            {
                var n = c.GetType().Name;
                switch (n)
                {
                    case "VRCContactReceiver": return "Contact";
                    case "VRCPhysBone": return "PhysBone";
                    case "Animator": return "Animator (" + c.name + ")";
                }
                if (n.StartsWith("ModularAvatar")) return "MA " + System.Text.RegularExpressions.Regex.Replace(n.Substring(13), "(?<=[a-z])(?=[A-Z])", " ");
                return n;
            }

            // Walks every serialized field of an object. Text equal to a parameter name counts as a use.
            void Strings(UnityEngine.Object o, string label, bool strong, bool local = false, bool menu = false)
            {
                if (o == null || !seen.Add((o, "s" + label + strong))) return;
                SerializedObject so;
                try { so = new SerializedObject(o); } catch { return; }
                var it = so.GetIterator();
                bool enter = true;
                int guard = 0;
                while (it.Next(enter) && guard++ < 200000)
                {
                    enter = true;
                    if (it.propertyType == SerializedPropertyType.String)
                    {
                        Hit(it.stringValue, label, o is Component ? o : null, strong, menu, local);
                        enter = false;
                    }
                    else if (it.propertyType == SerializedPropertyType.ObjectReference)
                    {
                        Ref(it.objectReferenceValue, label, strong);
                        enter = false;
                    }
                    else if (it.isArray && it.propertyType == SerializedPropertyType.Generic && it.arraySize > 5000) enter = false;
                }
            }

            void Ref(UnityEngine.Object r, string label, bool strong)
            {
                if (r == null) return;
                if (r is RuntimeAnimatorController rac) Controller(rac, label, strong);
                else if (r is BlendTree bt) Tree(bt, label, strong);
                else if (r.GetType().Name == "VRCExpressionsMenu") Menu(r, label, strong);
            }

            void Controller(RuntimeAnimatorController rac, string label, bool strong)
            {
                if (rac == null || !seen.Add((rac, label + strong))) return;
                if (rac is AnimatorOverrideController aoc) { Controller(aoc.runtimeAnimatorController, label, strong); return; }
                if (!(rac is AnimatorController ac)) return;
                foreach (var p in ac.parameters) Hit(p.name, label, ac, strong);
                foreach (var layer in ac.layers) StateMachine(layer.stateMachine, label, strong);
            }

            void StateMachine(AnimatorStateMachine sm, string label, bool strong)
            {
                if (sm == null) return;
                foreach (var b in sm.behaviours) Strings(b, label, strong);
                foreach (var st in sm.states)
                {
                    if (st.state == null) continue;
                    foreach (var b in st.state.behaviours) Strings(b, label, strong);
                    if (st.state.motion is BlendTree bt) Tree(bt, label, strong);
                    foreach (var n in new[] { st.state.speedParameter, st.state.cycleOffsetParameter, st.state.mirrorParameter, st.state.timeParameter }) Hit(n, label, null, strong);
                }
                foreach (var c in sm.stateMachines) StateMachine(c.stateMachine, label, strong);
            }

            void Tree(BlendTree bt, string label, bool strong)
            {
                if (bt == null || !seen.Add((bt, label + strong))) return;
                Hit(bt.blendParameter, label, null, strong);
                Hit(bt.blendParameterY, label, null, strong);
                foreach (var ch in bt.children)
                {
                    Hit(ch.directBlendParameter, label, null, strong);
                    if (ch.motion is BlendTree sub) Tree(sub, label, strong);
                }
            }

            void Menu(UnityEngine.Object menu, string label, bool strong)
            {
                if (menu == null || !seen.Add((menu, label + strong))) return;
                var it = new SerializedObject(menu).GetIterator();
                bool enter = true;
                while (it.Next(enter))
                {
                    enter = true;
                    if (it.propertyType == SerializedPropertyType.String)
                    {
                        var path = it.propertyPath;
                        if (path.EndsWith(".parameter.name") || path.Contains(".subParameters.Array.data[")) Hit(it.stringValue, label, menu, strong, true);
                        enter = false;
                    }
                    else if (it.propertyType == SerializedPropertyType.ObjectReference)
                    {
                        var r = it.objectReferenceValue;
                        if (r != null && r.GetType().Name == "VRCExpressionsMenu") Menu(r, label, strong);
                        enter = false;
                    }
                }
            }
        }

        // ---------------------------------------------------------------- upload build (NDMF), like Avatar Setup Doctor
        static int? BuildCount(ScanResult s, Dictionary<string, Row> byName, bool simulateFix)
        {
            var ndmf = Type.GetType("nadena.dev.ndmf.AvatarProcessor, nadena.dev.ndmf");
            var process = ndmf?.GetMethod("ProcessAvatar", new[] { typeof(GameObject) });
            if (process == null) return null;
            GameObject copy = null;
            ScriptableObject epCopy = null;
            try
            {
                copy = UnityEngine.Object.Instantiate(s.root, s.isAsset ? null : s.root.transform.parent);
                copy.name = s.root.name;
                copy.SetActive(true);
                if (simulateFix)
                {
                    // the 1-click fix on throw-away copies only (the avatar copy and a copy of the Expression Parameters)
                    foreach (var md in MaEdits(s))
                    {
                        var cc = Same(md.comp, s.root.transform, copy.transform);
                        if (cc == null) continue;
                        var mso = new SerializedObject(cc); ApplyMa(mso, md); mso.ApplyModifiedPropertiesWithoutUndo();
                    }
                    var edits = EpEdits(s);
                    if (edits.Count > 0 && s.ep != null)
                    {
                        epCopy = UnityEngine.Object.Instantiate(s.ep);
                        var eso = new SerializedObject(epCopy); ApplyEp(eso, edits); eso.ApplyModifiedPropertiesWithoutUndo();
                        var cso = new SerializedObject(Descriptor(copy));
                        cso.FindProperty("expressionParameters").objectReferenceValue = epCopy;
                        cso.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                process.Invoke(null, new object[] { copy });
                var d = Descriptor(copy);
                if (d == null) return null;
                var so = new SerializedObject(d);
                var custom = so.FindProperty("customExpressions");
                var prm = so.FindProperty("expressionParameters")?.objectReferenceValue;
                if (prm == null || (custom != null && !custom.boolValue)) return 0;
                int bits = SdkCost(prm);
                if (simulateFix) return bits;
                // Parameters that only appear after the build (added by other tools, e.g. MA Menu Item / lilycalInventory)
                var arr = new SerializedObject(prm).FindProperty("parameters");
                for (int i = 0; arr != null && i < arr.arraySize; i++)
                {
                    var el = arr.GetArrayElementAtIndex(i);
                    var name = el.FindPropertyRelative("name")?.stringValue ?? "";
                    if (string.IsNullOrEmpty(name) || byName.ContainsKey(name)) continue;
                    if (el.FindPropertyRelative("networkSynced")?.boolValue == false) continue;
                    int vt = el.FindPropertyRelative("valueType")?.enumValueIndex ?? 0;
                    var r = new Row { name = name, type = vt, synced = true, bits = Cost(vt), fromBuild = true };
                    r.usedBy.Add("added at upload");
                    byName[name] = r; s.rows.Add(r);
                }
                return bits;
            }
            catch (Exception e)
            {
                if (simulateFix) return null;
                s.buildError = (e.InnerException ?? e).Message;
                Debug.LogWarning("[Parameter Bit Saver] " + L.T("Could not build a copy for counting, so the count is before the build: ") + s.buildError);
                return null;
            }
            finally
            {
                if (copy != null) UnityEngine.Object.DestroyImmediate(copy);
                if (epCopy != null) UnityEngine.Object.DestroyImmediate(epCopy);
                try { ndmf.GetMethod("CleanTemporaryAssets")?.Invoke(null, null); } catch { }
            }
        }

        // The SDK's own count (Expression Parameters CalcTotalCost). -1 when the SDK method is missing.
        public static int SdkCost(UnityEngine.Object prm)
        {
            var calc = prm?.GetType().GetMethod("CalcTotalCost", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
            return calc != null ? (int)calc.Invoke(prm, null) : -1;
        }

        public static string TypeName(int t) => t == 2 ? "Bool" : t == 1 ? "Float" : "Int";
    }
}
