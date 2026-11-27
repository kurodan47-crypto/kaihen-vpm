// Avatar Grounding Fixer: diagnosis (floating, sinking feet, wrong view position, odd height).
// Official facts (VRChat Creator Docs):
//  - View Position = where your camera is. Put it between the avatar's eyes. With a very large head,
//    feet can lift off the ground when looking up/down; then put it where a normal-size head's eyes would be.
//    https://creators.vrchat.com/avatars/creating-your-first-avatar/
//  - Avatars work best about 0.5-5 m tall. Place the avatar at (0,0,0) and upright. (same page)
//  - "Prefab Height" = eye height set by the View Position. https://creators.vrchat.com/avatars/avatar-scaling
// Everything else marked "guess" below is community experience, not stated in the docs.
// VRChat SDK types are looked up by name, so this compiles and runs without the SDK.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GroundingFixer
{
    public enum Level { OK, Info, Warn, Error }
    internal enum FixKind { None, ViewPosition, RootTransform, Ground }

    internal class DiagItem
    {
        public Level level;
        public string category;
        public string title;
        public string why;
        public string howTo;
        public bool guess;            // cause is not confirmed by VRChat docs
        public string slug;           // error guide page, null = no "Learn more"
        public UnityEngine.Object target;
        public FixKind fix;
    }

    internal class Measure
    {
        public GameObject root;
        public Component descriptor;
        public Animator animator;
        public Transform hips, head, leftEye, rightEye, leftFoot, rightFoot, armature;
        public Vector3 viewWorld;      // View Position in world space
        public float lowestY = float.NaN; // lowest visible vertex (world)
        public string lowestName;
        public bool lowestFromBounds;  // could not read vertices, used bounds
        public float GroundY => root.transform.position.y;
        public float Gap => lowestY - GroundY; // + floating / - sinking
        public bool HasEyes => leftEye != null && rightEye != null;
        public Vector3 EyeCenter => HasEyes ? (leftEye.position + rightEye.position) * 0.5f : Vector3.zero;
        public GFGamePose.Result game;  // soles in VRChat's standing pose (set by Run)
    }

    internal static class GFDiagnosis
    {
        public const float GapTolerance = 0.01f;   // 1 cm
        public const float ViewTolerance = 0.03f;  // 3 cm
        public const float ViewForward = 0.02f;    // the 1-click fix puts the view 2 cm in front of the eyes (common practice)

        public static Component Descriptor(GameObject g) =>
            g == null ? null : g.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "VRCAvatarDescriptor");

        public static List<GameObject> AvatarsInScenes()
        {
            var list = new List<GameObject>();
            for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                foreach (var r in scene.GetRootGameObjects())
                    foreach (var t in r.GetComponentsInChildren<Transform>(true))
                        if (Descriptor(t.gameObject) != null) list.Add(t.gameObject);
            }
            return list;
        }

        public static Measure MeasureAvatar(GameObject root)
        {
            var m = new Measure { root = root, descriptor = Descriptor(root), animator = root.GetComponent<Animator>() };
            if (m.animator != null && m.animator.avatar != null && m.animator.avatar.isHuman)
            {
                m.hips = m.animator.GetBoneTransform(HumanBodyBones.Hips);
                m.head = m.animator.GetBoneTransform(HumanBodyBones.Head);
                m.leftEye = m.animator.GetBoneTransform(HumanBodyBones.LeftEye);
                m.rightEye = m.animator.GetBoneTransform(HumanBodyBones.RightEye);
                m.leftFoot = m.animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                m.rightFoot = m.animator.GetBoneTransform(HumanBodyBones.RightFoot);
            }
            if (m.hips == null) m.hips = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.ToLowerInvariant().Contains("hips"));
            if (m.hips != null)
            {
                var a = m.hips;
                while (a.parent != null && a.parent != root.transform) a = a.parent;
                m.armature = a.parent == root.transform ? a : null;
            }
            var view = m.descriptor != null ? Field<Vector3>(m.descriptor, "ViewPosition") : Vector3.zero;
            m.viewWorld = root.transform.TransformPoint(view);
            Lowest(m);
            return m;
        }

        static bool EditorOnly(Transform t, Transform root)
        {
            for (var c = t; c != null; c = c.parent)
            {
                if (c.CompareTag("EditorOnly")) return true;
                if (c == root) break;
            }
            return false;
        }

        // Lowest point of the visible meshes (usually the shoe soles).
        static void Lowest(Measure m)
        {
            var rt = m.root.transform;
            foreach (var r in m.root.GetComponentsInChildren<Renderer>(false))
            {
                if (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer)) continue;
                if (!r.enabled || EditorOnly(r.transform, rt)) continue;
                // No mesh = nothing is drawn (e.g. an empty merge target of Avatar Optimizer); its bounds are meaningless.
                if (r is SkinnedMeshRenderer s0 && s0.sharedMesh == null) continue;
                if (r is MeshRenderer && (r.GetComponent<MeshFilter>() == null || r.GetComponent<MeshFilter>().sharedMesh == null)) continue;
                float y = float.NaN; bool fromBounds = false;
                try
                {
                    Vector3[] verts = null;
                    Func<Vector3, Vector3> toWorld = null;
                    if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                    {
                        var baked = new Mesh();
                        smr.BakeMesh(baked, true); // scale included -> only position + rotation remain
                        verts = baked.vertices;
                        UnityEngine.Object.DestroyImmediate(baked);
                        var p = smr.transform.position; var q = smr.transform.rotation;
                        toWorld = v => p + q * v;
                    }
                    else if (r is MeshRenderer)
                    {
                        var mf = r.GetComponent<MeshFilter>();
                        if (mf != null && mf.sharedMesh != null) { verts = mf.sharedMesh.vertices; var tr = r.transform; toWorld = v => tr.TransformPoint(v); }
                    }
                    if (verts != null && verts.Length > 0) y = verts.Min(v => toWorld(v).y);
                }
                catch { }
                if (float.IsNaN(y)) { y = r.bounds.min.y; fromBounds = true; }
                if (float.IsNaN(m.lowestY) || y < m.lowestY) { m.lowestY = y; m.lowestName = r.name; m.lowestFromBounds = fromBounds; }
            }
        }

        public static List<DiagItem> Run(GameObject root, out Measure m)
        {
            var list = new List<DiagItem>();
            m = MeasureAvatar(root);
            try
            {
                EditorUtility.DisplayProgressBar("Avatar Grounding Fixer", L.T("Measuring in the standing pose..."), 0.5f);
                m.game = GFGamePose.Measure(root);
            }
            catch (Exception e) { Debug.LogWarning("[Avatar Grounding Fixer] " + e.Message); }
            finally { EditorUtility.ClearProgressBar(); }
            var mm = m;
            void Safe(string name, Action a)
            {
                try { a(); }
                catch (Exception e) { list.Add(new DiagItem { level = Level.Info, category = name, title = L.T("This check could not be run"), why = e.Message }); }
            }
            Safe("Avatar", () => CheckDescriptor(list, mm));
            Safe("Root", () => CheckRoot(list, mm));
            Safe("Rig", () => CheckRig(list, mm));
            Safe("Ground", () => CheckGround(list, mm));
            Safe("View Position", () => CheckView(list, mm));
            Safe("Height", () => CheckHeight(list, mm));
            Safe("Import", () => CheckImport(list, mm));
            Safe("Animation", () => CheckLocomotion(list, mm));
            foreach (var i in list) if (i.slug == null) i.slug = SlugFor(i.category);
            return list.OrderByDescending(i => (int)i.level).ToList();
        }

        // Error guide pages: feet / view have their own page, other grounding causes go to "avatar floating"
        static string SlugFor(string category)
        {
            switch (category)
            {
                case "Ground": return "feet-not-touching-ground";
                case "View Position": case "Height": return "view-position-wrong";
                case "Root": case "Rig": case "Import": case "Animation": return "avatar-floating";
                default: return null;
            }
        }

        static DiagItem Ok(string cat, string title) => new DiagItem { level = Level.OK, category = cat, title = title };

        static void CheckDescriptor(List<DiagItem> list, Measure m)
        {
            if (m.descriptor != null) { list.Add(Ok("Avatar", L.T("VRC Avatar Descriptor found"))); return; }
            list.Add(new DiagItem { level = Level.Warn, category = "Avatar", title = L.T("No VRC Avatar Descriptor on this object"),
                why = L.T("The View Position lives in the Avatar Descriptor. Without it (or without the VRChat SDK) the view checks are skipped."),
                howTo = L.T("Select the avatar's top object (the one with the VRC Avatar Descriptor), or install the VRChat SDK (Avatars).") });
        }

        static void CheckRoot(List<DiagItem> list, Measure m)
        {
            var t = m.root.transform;
            bool posOff = t.position.sqrMagnitude > 1e-6f, rotOff = Quaternion.Angle(t.rotation, Quaternion.identity) > 0.1f;
            var s = t.localScale; bool scaleOff = (s - Vector3.one).sqrMagnitude > 1e-6f;
            bool nonUniform = Mathf.Abs(s.x - s.y) > 1e-4f || Mathf.Abs(s.y - s.z) > 1e-4f;
            if (!posOff && !rotOff && !scaleOff) { list.Add(Ok("Root", L.T("Avatar root is at (0,0,0), not rotated, scale 1"))); return; }
            var parts = new List<string>();
            if (posOff) parts.Add(L.F("position {0}", Fmt(t.position)));
            if (rotOff) parts.Add(L.F("rotation {0}", Fmt(t.rotation.eulerAngles)));
            if (scaleOff) parts.Add(L.F("scale {0}", Fmt(s)));
            list.Add(new DiagItem
            {
                level = rotOff || scaleOff ? Level.Warn : Level.Info, category = "Root",
                title = L.F("Avatar root is not clean: {0}", string.Join(L.Sep, parts)),
                why = L.T("VRChat's guide says to place the avatar at (0,0,0) and upright. A rotated or scaled root is a common cause of a wrong height, a shifted view and floating after upload (guess: from community reports).")
                    + (nonUniform ? " " + L.T("The scale is not the same on all axes, which also distorts the avatar.") : ""),
                howTo = L.T("Set the root's Position and Rotation to 0 and Scale to 1. If the root was scaled to resize the avatar, move that scale to the children first (the 1-click fix does this and keeps the size)."),
                guess = true, target = m.root, fix = FixKind.RootTransform
            });
        }

        static void CheckRig(List<DiagItem> list, Measure m)
        {
            var a = m.animator;
            if (a == null || a.avatar == null)
            {
                list.Add(new DiagItem { level = Level.Error, category = "Rig", title = L.T("The root has no Animator with an Avatar (rig)"),
                    why = L.T("Without a Humanoid rig VRChat cannot place the feet and head, so height, view and feet go wrong."),
                    howTo = L.T("Select the model file (FBX), set Rig > Animation Type to Humanoid, Apply, and use that Avatar in the root's Animator."), target = m.root });
                return;
            }
            if (!a.avatar.isHuman)
            {
                list.Add(new DiagItem { level = Level.Warn, category = "Rig", title = L.F("The rig is Generic, not Humanoid ({0})", a.avatar.name),
                    why = L.T("Generic avatars get no full-body IK, so feet are not placed on the ground and the height is not calibrated."),
                    howTo = L.T("Select the model file (FBX), set Rig > Animation Type to Humanoid and Apply. Skip this only if the avatar is not human-shaped on purpose."), target = a.avatar });
                return;
            }
            if (!a.avatar.isValid)
                list.Add(new DiagItem { level = Level.Error, category = "Rig", title = L.T("The Humanoid rig is invalid"),
                    why = L.T("Unity could not map the bones, so VRChat cannot pose the avatar correctly."),
                    howTo = L.T("Open the model file's Rig tab, press Configure, fix the red bones and Apply."), target = a.avatar });
            else list.Add(Ok("Rig", L.F("Humanoid rig: {0}", a.avatar.name)));

            if (m.armature != null)
            {
                var t = m.armature;
                bool off = Quaternion.Angle(t.localRotation, Quaternion.identity) > 0.1f && Mathf.Abs(Quaternion.Angle(t.localRotation, Quaternion.Euler(-90, 0, 0))) > 0.1f
                           || Mathf.Abs(t.localScale.x - t.localScale.y) > 1e-4f || Mathf.Abs(t.localScale.y - t.localScale.z) > 1e-4f;
                var title = L.F("Armature \"{0}\": position {1}, rotation {2}, scale {3}", t.name, Fmt(t.localPosition), Fmt(t.localRotation.eulerAngles), Fmt(t.localScale));
                if (!off) list.Add(Ok("Rig", title));
                else list.Add(new DiagItem { level = Level.Info, category = "Rig", title = title,
                    why = L.T("An unusual Armature rotation or uneven scale can make feet and view shift after upload (guess)."),
                    howTo = L.T("Compare with the avatar's original prefab. If you changed it by hand, put it back."), guess = true, target = t });
            }
        }

        static void CheckGround(List<DiagItem> list, Measure m)
        {
            var g = m.game;
            if (g == null || float.IsNaN(g.gap)) return;
            var gap = g.gap;
            var how = (g.posed ? L.T("Measured on a copy in VRChat's standing pose") : L.T("Measured on a copy in the scene pose (VRChat's standing animation was not found)"))
                      + (g.built ? L.T(", built like an upload (Modular Avatar / NDMF)") : "") + ". ";
            var detail = how + L.F("Lowest point: \"{0}\" at {1:+0.000;-0.000} m from the ground (avatar root). ", g.lowestName, gap);
            if (!float.IsNaN(m.lowestY) && Mathf.Abs(m.Gap - gap) > 0.005f)
                detail += L.F("In the scene (not animated) it is {0:+0.000;-0.000} m, but the scene pose is not what VRChat shows. ", m.Gap);
            if (Mathf.Abs(gap) <= GapTolerance) { list.Add(Ok("Ground", L.F("Soles touch the ground in game ({0:+0.000;-0.000} m)", gap))); return; }
            bool canFix = m.armature != null && m.animator != null && m.animator.avatar != null && m.animator.avatar.isHuman && m.animator.avatar.isValid;
            list.Add(new DiagItem
            {
                level = Mathf.Abs(gap) > 0.03f ? Level.Warn : Level.Info, category = "Ground",
                title = gap > 0 ? L.F("Soles are {0:F1} cm above the ground in game (floating)", gap * 100) : L.F("Soles are {0:F1} cm below the ground in game (sinking)", -gap * 100),
                why = detail + L.T("In game the Humanoid rig places the hips, so the height comes from the rig (Avatar) and how the outfits sit on the body. Moving the Armature in the scene does not change it."),
                howTo = L.T("Use the 1-click fix: it makes a copy of the Humanoid Avatar with the hips height adjusted and sets it in the Animator (the scene does not move). By hand: in the model file's Rig > Configure, move the Hips by the same amount, or fix the shoes' position in the outfit. Check that only the shoes, not hair or a skirt, are the lowest point."),
                target = m.armature != null ? (UnityEngine.Object)m.armature : m.root, fix = canFix ? FixKind.Ground : FixKind.None
            });
        }

        static void CheckView(List<DiagItem> list, Measure m)
        {
            if (m.descriptor == null) return;
            var scale = Mathf.Max(0.01f, m.root.transform.lossyScale.y);
            if (m.HasEyes)
            {
                var target = m.EyeCenter + m.root.transform.forward * ViewForward * scale;
                var d = m.viewWorld - target;
                if (d.magnitude <= ViewTolerance * scale) { list.Add(Ok("View Position", L.T("View Position is between the eyes"))); return; }
                list.Add(new DiagItem
                {
                    level = d.magnitude > 0.1f * scale ? Level.Error : Level.Warn, category = "View Position",
                    title = L.F("View Position is {0:F1} cm away from between the eyes (up {1:+0.0;-0.0} / forward {2:+0.0;-0.0} / side {3:+0.0;-0.0} cm)",
                        d.magnitude * 100, Vector3.Dot(d, m.root.transform.up) * 100, Vector3.Dot(d, m.root.transform.forward) * 100, Vector3.Dot(d, m.root.transform.right) * 100),
                    why = L.T("VRChat's guide says to put the View Position between the avatar's eyes. It is your camera, and it also sets the avatar's height (eye height), so a wrong value makes you see from the wrong place and can change your size."),
                    howTo = L.T("In the Avatar Descriptor, press Edit under View and drag the point between the eyes, slightly in front. If the head is very large, put it where a normal-size head's eyes would be (VRChat's guide: a big head can lift the feet when looking up or down)."),
                    target = m.descriptor, fix = FixKind.ViewPosition
                });
                return;
            }
            if (m.head != null)
            {
                float above = Vector3.Dot(m.viewWorld - m.head.position, m.root.transform.up);
                bool bad = above < 0 || above > 0.3f * scale;
                var title = L.F("No eye bones. View Position is {0:F1} cm above the Head bone", above * 100);
                if (!bad) { list.Add(new DiagItem { level = Level.Info, category = "View Position", title = title, why = L.T("Without eye bones the tool cannot check exactly. It looks plausible."), howTo = L.T("Check in the scene that the View Position (gray ball in Edit mode) is between the eyes.") }); return; }
                list.Add(new DiagItem { level = Level.Warn, category = "View Position", title = title,
                    why = L.T("The View Position should be between the eyes, which is a little above the Head bone. Below the head bone or far above it, your view and height will be wrong."),
                    howTo = L.T("In the Avatar Descriptor, press Edit under View and drag the point between the eyes, slightly in front."), target = m.descriptor });
            }
        }

        static void CheckHeight(List<DiagItem> list, Measure m)
        {
            if (m.descriptor == null) return;
            float eye = Vector3.Dot(m.viewWorld - m.root.transform.position, m.root.transform.up);
            if (eye <= 0.01f)
            {
                list.Add(new DiagItem { level = Level.Error, category = "Height", title = L.F("View Position is at or below the ground ({0:F2} m)", eye),
                    why = L.T("The eye height comes from the View Position. At the ground, the avatar becomes tiny or the view ends up on the floor."),
                    howTo = L.T("Set the View Position between the eyes (Avatar Descriptor > View > Edit)."), target = m.descriptor, fix = m.HasEyes ? FixKind.ViewPosition : FixKind.None });
                return;
            }
            var title = L.F("Eye height (from the View Position): {0:F2} m", eye);
            if (eye < 0.45f || eye > 4.7f)
                list.Add(new DiagItem { level = Level.Warn, category = "Height", title = title,
                    why = L.T("VRChat's guide says avatars work best about 0.5-5 m tall. Very small or very large avatars behave oddly (floating, odd IK)."),
                    howTo = L.T("Check the root and Armature scale and the model's import Scale Factor. Compare with a 1 m cube in the scene."), target = m.root });
            else list.Add(Ok("Height", title));

            if (m.hips != null)
            {
                float hips = Vector3.Dot(m.hips.position - m.root.transform.position, m.root.transform.up);
                float ratio = hips / eye;
                // Typical human proportions: hips about 0.55-0.6 of eye height. Outside 0.35-0.75 is extreme (guess).
                if (ratio < 0.35f || ratio > 0.75f)
                    list.Add(new DiagItem { level = Level.Warn, category = "Height", title = L.F("Hips height is unusual: {0:F2} m ({1:P0} of eye height)", hips, ratio),
                        why = L.T("Very short or very long legs compared to the eye height often make the avatar float, crouch or sink in VRChat (guess: from community reports). It can also mean the View Position or the rig is wrong."),
                        howTo = L.T("First check the View Position and the Humanoid rig. If the proportions are intended (chibi, tall heels), test in VRChat and adjust the View Position slightly."), guess = true, target = m.hips, slug = "avatar-floating" });
            }
        }

        static void CheckImport(List<DiagItem> list, Measure m)
        {
            if (m.animator == null || m.animator.avatar == null) return;
            var path = AssetDatabase.GetAssetPath(m.animator.avatar);
            if (!(AssetImporter.GetAtPath(path) is ModelImporter mi)) return;
            var issues = new List<string>();
            if (Mathf.Abs(mi.globalScale - 1f) > 1e-4f) issues.Add(L.F("Scale Factor {0}", mi.globalScale));
            if (!mi.useFileUnits) issues.Add(L.T("Convert Units off"));
            if (issues.Count == 0) { list.Add(Ok("Import", L.F("Model import scale is default ({0})", System.IO.Path.GetFileName(path)))); return; }
            list.Add(new DiagItem { level = Level.Info, category = "Import", title = L.F("Model import settings changed: {0}", string.Join(L.Sep, issues)),
                why = L.T("Changing the import scale after setting up the avatar resizes the body but not the View Position, so the view and feet shift (guess)."),
                howTo = L.T("If the avatar looked right before, put Scale Factor back to 1 and Convert Units on in the model file's Model tab. If you changed it on purpose, re-check the View Position."), guess = true,
                target = AssetDatabase.LoadMainAssetAtPath(path) });
        }

        // Custom Base (locomotion) layer with animations that move the body up/down
        static void CheckLocomotion(List<DiagItem> list, Measure m)
        {
            if (m.descriptor == null) return;
            if (!Field<bool>(m.descriptor, "customizeAnimationLayers")) return;
            var layers = Field<Array>(m.descriptor, "baseAnimationLayers");
            if (layers == null) return;
            foreach (var layer in layers)
            {
                if (layer == null) continue;
                var type = Field<object>(layer, "type");
                if (type == null || type.ToString() != "Base") continue;
                if (Field<bool>(layer, "isDefault")) return;
                var ctrl = Field<RuntimeAnimatorController>(layer, "animatorController");
                if (ctrl == null) return;
                var moving = new List<string>();
                foreach (var clip in ctrl.animationClips.Distinct())
                {
                    if (clip == null) continue;
                    foreach (var b in AnimationUtility.GetCurveBindings(clip))
                    {
                        if (b.propertyName != "RootT.y") continue;
                        var c = AnimationUtility.GetEditorCurve(clip, b);
                        if (c == null || c.keys.Length == 0) continue;
                        float min = c.keys.Min(k => k.value), max = c.keys.Max(k => k.value);
                        if (max - min > 0.15f) { moving.Add(clip.name); break; }
                    }
                }
                if (moving.Count == 0)
                {
                    list.Add(new DiagItem { level = Level.Info, category = "Animation", title = L.F("Custom locomotion (Base layer): {0}", ctrl.name),
                        why = L.T("A custom walking/standing controller can change how high the avatar stands (guess)."),
                        howTo = L.T("If the avatar floats only while moving or standing still, test with the default Base layer (tick Default in the Avatar Descriptor)."), guess = true, target = ctrl });
                    return;
                }
                list.Add(new DiagItem { level = Level.Warn, category = "Animation", title = L.F("Custom locomotion moves the body height a lot: {0}", string.Join(L.Sep, moving.Take(5))),
                    why = L.T("These animations raise or lower the body (RootT.y). Avatars often float or sink only in some poses because of this (guess)."),
                    howTo = L.T("Test with the default Base layer (tick Default in the Avatar Descriptor). If that fixes it, replace or fix the locomotion animations."), guess = true, target = ctrl });
                return;
            }
        }

        public static T Field<T>(object o, string name)
        {
            var f = o.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (f == null) return default(T);
            var v = f.GetValue(o);
            return v is T tv ? tv : default(T);
        }

        static string Fmt(Vector3 v) => string.Format("({0:0.###}, {1:0.###}, {2:0.###})", v.x, v.y, v.z);

        public static string LevelText(Level l) => l == Level.Error ? L.T("Fix") : l == Level.Warn ? L.T("Warning") : l == Level.Info ? L.T("Info") : "OK";

        public static string ToText(List<DiagItem> items, GameObject root)
        {
            var lines = new List<string> { L.F("# Avatar Grounding Fixer v{0} ({1:yyyy-MM-dd HH:mm}, Unity {2}) - {3}", GFWindow.Version, DateTime.Now, Application.unityVersion, root.name) };
            foreach (var i in items)
            {
                lines.Add(L.F("[{0}] {1}: {2}", LevelText(i.level), L.T(i.category), i.title) + (i.guess ? L.T(" (guess)") : ""));
                if (i.level != Level.OK)
                {
                    if (!string.IsNullOrEmpty(i.why)) lines.Add(L.T("  Why: ") + i.why);
                    if (!string.IsNullOrEmpty(i.howTo)) lines.Add(L.T("  How to fix: ") + i.howTo);
                }
            }
            return string.Join("\n", lines);
        }
    }
}
