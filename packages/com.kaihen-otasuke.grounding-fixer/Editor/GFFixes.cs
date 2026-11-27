// Avatar Grounding Fixer: 1-click hook.
// The free edition has no fix code. The Pro edition adds Editor/Pro/GFProFix.cs, which sets the hook on load.
// Free build = delete the Editor/Pro folder.
using System;
using UnityEngine;

namespace GroundingFixer
{
    internal static class GFFixes
    {
        // (avatar, fixes to run, duplicate first?) -> avatar to show afterwards (the copy, if one was made)
        public static Func<GameObject, FixKind[], bool, GameObject> Apply = null;

        public static bool IsPro => typeof(GFFixes).Assembly.GetType("GroundingFixer.ProEdition") != null;

        public static string Label(FixKind k)
        {
            switch (k)
            {
                case FixKind.ViewPosition: return L.T("Put View Position between the eyes");
                case FixKind.RootTransform: return L.T("Clean up the root (keeps the size)");
                case FixKind.Ground: return L.T("Move soles to the ground");
            }
            return "";
        }
    }
}
