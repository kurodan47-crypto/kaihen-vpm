// Parameter Bit Saver: 1-click fix hook.
// The free edition has no fix code at all. The Pro edition adds Editor/Pro/PBSProFixes.cs,
// which fills the hook when the editor loads. Free build = delete the Editor/Pro folder.
using System;

namespace ParameterBitSaver
{
    internal static class PBSFixes
    {
        // scan result -> message to show. Changes only rows marked Unused / Duplicate / Empty.
        public static Func<ScanResult, string> FixMarked = null;

        public static bool IsPro => typeof(PBSFixes).Assembly.GetType("ParameterBitSaver.ProEdition") != null;
    }
}
