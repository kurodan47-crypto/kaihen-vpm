// Avatar Grounding Fixer: measure the soles the way VRChat shows them.
// In the scene the avatar stands in its import pose, but in game a Humanoid animation places the hips
// from the Avatar (rig) definition, so moving the Armature in the scene does not change the in-game height.
// Measured (KaihenDev 2026-11-01): Felis, Armature moved -5 cm -> scene says sinking, game is +5 cm floating.
// So we measure a copy: build it like an upload (NDMF / Modular Avatar, when installed), play VRChat's
// standing animation (proxy_stand_still from the SDK), then take the lowest visible vertex.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GroundingFixer
{
    internal static class GFGamePose
    {
        const string StandClip = "proxy_stand_still";

        public class Result
        {
            public float gap = float.NaN;  // lowest point - root, + floating / - sinking (m, world)
            public string lowestName;
            public bool built;             // NDMF build ran (outfits merged as in an upload)
            public bool posed;             // the standing animation was played
        }

        static AnimationClip clip;
        static AnimationClip Clip()
        {
            if (clip != null) return clip;
            foreach (var g in AssetDatabase.FindAssets(StandClip + " t:AnimationClip"))
            {
                var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g));
                if (c != null && c.name == StandClip && c.isHumanMotion) return clip = c;
            }
            return null;
        }

        static Type Ndmf => Type.GetType("nadena.dev.ndmf.AvatarProcessor, nadena.dev.ndmf");

        public static Result Measure(GameObject root)
        {
            var r = new Result();
            var copy = UnityEngine.Object.Instantiate(root, root.transform.parent);
            copy.name = root.name;
            copy.transform.SetPositionAndRotation(root.transform.position, root.transform.rotation);
            copy.SetActive(true);
            bool startedMode = false;
            try
            {
                var ndmf = Ndmf;
                if (ndmf != null)
                {
                    try
                    {
                        ndmf.GetMethod("ProcessAvatar", new[] { typeof(GameObject) })?.Invoke(null, new object[] { copy });
                        r.built = true;
                    }
                    catch (Exception e) { Debug.LogWarning("[Avatar Grounding Fixer] Build for measuring failed, measuring without it: " + (e.InnerException ?? e).Message); }
                }
                var anim = copy.GetComponent<Animator>();
                var c = Clip();
                if (c != null && anim != null && anim.avatar != null && anim.avatar.isHuman && anim.avatar.isValid)
                {
                    if (!AnimationMode.InAnimationMode()) { AnimationMode.StartAnimationMode(); startedMode = true; }
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(copy, c, 0f);
                    AnimationMode.EndSampling();
                    r.posed = true;
                }
                var m = GFDiagnosis.MeasureAvatar(copy);
                r.gap = m.Gap;
                r.lowestName = m.lowestName;
            }
            finally
            {
                if (startedMode) AnimationMode.StopAnimationMode();
                UnityEngine.Object.DestroyImmediate(copy);
                if (r.built) try { Ndmf?.GetMethod("CleanTemporaryAssets")?.Invoke(null, null); } catch { }
            }
            return r;
        }

        // The Humanoid definition with the base Armature shifted up by k (root space). The scene is not changed.
        // In game the whole avatar moves by about k (Felis: k -5 cm -> -4.8 cm). The fix measures again and corrects once.
        public static Avatar BuildShifted(GameObject root, Avatar source, float k)
        {
            var tmp = UnityEngine.Object.Instantiate(root);
            tmp.name = root.name;
            try
            {
                tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var arm = GFDiagnosis.MeasureAvatar(tmp).armature;
                if (arm == null) return null;
                // Outfits with their own Armature use the same bone names; keep only the base one, as the rig needs unique names.
                foreach (Transform t in tmp.transform.Cast<Transform>().ToList()) if (t != arm) UnityEngine.Object.DestroyImmediate(t.gameObject);
                // Start from the rig's own pose, not the scene's: if bones were moved in the scene (by hand, or by
                // Grounding Fixer v1.0 which moved the Armature), that is already part of how the outfits sit in game.
                // Only the Armature's height changes, so the in-game height moves by about k.
                var hd = source.humanDescription;
                var src = new Dictionary<string, SkeletonBone>();
                foreach (var b in hd.skeleton) if (!src.ContainsKey(b.name)) src[b.name] = b;
                float kLocal = k / Mathf.Max(0.01f, root.transform.lossyScale.y);
                hd.skeleton = tmp.GetComponentsInChildren<Transform>(true).Select(t =>
                {
                    // a new SkeletonBone, not the source's: that one also remembers the model file's parent name
                    SkeletonBone sb = default;
                    bool fromRig = t != tmp.transform && src.TryGetValue(t.name, out sb);
                    var bone = new SkeletonBone { name = t.name,
                        position = fromRig ? sb.position : t.localPosition, rotation = fromRig ? sb.rotation : t.localRotation, scale = fromRig ? sb.scale : t.localScale };
                    if (t == arm) bone.position += Vector3.up * kLocal;
                    return bone;
                }).ToArray();
                var a = AvatarBuilder.BuildHumanAvatar(tmp, hd);
                if (a == null || !a.isValid || !a.isHuman) return null;
                a.name = source.name.Replace(" (Grounded)", "") + " (Grounded)";
                return a;
            }
            finally { UnityEngine.Object.DestroyImmediate(tmp); }
        }
    }
}
