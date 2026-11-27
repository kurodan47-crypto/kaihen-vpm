// Links from the tool to the VRChat avatar error guide (site) and to the other Kaihen Otasuke tools.
// The guide opens in the language shown in the tool (English = /en/<slug>/, Japanese = /<slug>/), with UTM tags.
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GroundingFixer
{
    internal static class Links
    {
        const string GuideBase = "https://kurodan47-crypto.github.io/vrchat-kaihen-error/";
        const string Campaign = "avatar-grounding-fixer";

        // Store pages of the tools: English -> Jinxxy, Japanese -> BOOTH. Empty = not shown.
        static readonly (string en, string ja) UrlKaihen = ("https://jinxxy.com/kurodan/avatar-setup-doctor", "https://kaihen-otasuke.booth.pm/items/9023883");
        static readonly (string en, string ja) UrlPerf = ("https://jinxxy.com/kurodan/performance-rank-doctor", "https://kaihen-otasuke.booth.pm/items/9062155");
        static readonly (string en, string ja) UrlPB = ("https://jinxxy.com/kurodan/quest-physbone-keeper", "https://kaihen-otasuke.booth.pm/items/9062189");
        static readonly (string en, string ja) UrlGF = ("https://jinxxy.com/kurodan/avatar-grounding-fixer", "https://kaihen-otasuke.booth.pm/items/9063228");
        // The 5-tool bundle (shown in the free edition only). English -> Jinxxy, Japanese -> BOOTH.
        static readonly (string en, string ja) UrlBundle = ("https://jinxxy.com/kurodan/avatar-helper-bundle", "https://kaihen-otasuke.booth.pm/items/9028270");

        // Upgrade box (v11/19). The 6-tool bundle = Setup Doctor, Clipping Checker, Performance Rank Doctor, Quest PhysBone Keeper,
        // Grounding Fixer, Parameter Bit Saver. This tool is in it.
        static readonly bool InBundle = true;
        // Prices of this tool's paid version (Jinxxy / BOOTH).
        const string PriceEn = "$5", PriceJa = "800円";
        // Jinxxy bundle sale: 30% off, Japan time 2026-11-27 0:00 to 12-02 0:00 (= UTC 11-26 15:00 to 12-01 15:00). English only.
        static readonly DateTime SaleStartUtc = new DateTime(2026, 11, 26, 15, 0, 0, DateTimeKind.Utc), SaleEndUtc = new DateTime(2026, 12, 1, 15, 0, 0, DateTimeKind.Utc);
        internal static DateTime? NowOverride; // tests only
        public static bool SaleAt(DateTime utc) => !(L.Ja) && utc >= SaleStartUtc && utc < SaleEndUtc;
        public static bool SaleNow => SaleAt(NowOverride ?? DateTime.UtcNow);
        static string BundleLabel => SaleNow ? L.T("All 6 tools – $10.50 (30% off until Dec 1)") : L.T("All 6 tools – $15 (save $16)");

        static readonly (string id, string name, string desc, (string en, string ja) urls)[] Tools =
        {
            ("kaihen-otasuke", "Avatar Setup Doctor", "Finds why your avatar won't upload or looks broken (pink materials, missing scripts, outfits) and explains the fix.", UrlKaihen),
            ("performance-rank-doctor", "Performance Rank Doctor", "Shows why your avatar is Poor / Very Poor on PC and Quest and what to fix first.", UrlPerf),
            ("quest-physbone-keeper", "Quest PhysBone Keeper", "Keeps hair and skirts moving on Quest by choosing which PhysBones fit the limits.", UrlPB),
            ("avatar-grounding-fixer", "Avatar Grounding Fixer", "Fixes a floating avatar, sinking feet and a wrong view position.", UrlGF),
        };

        // Store page in the tool's language, with UTM tags so the shop can see what came from the tool. "" = no page yet.
        public static string StoreUrl(string id, string content)
        {
            var t = Tools.FirstOrDefault(x => x.id == id);
            var u = !L.Ja ? t.urls.en : t.urls.ja;
            return string.IsNullOrEmpty(u) ? "" : u + "?utm_source=tool&utm_medium=app&utm_campaign=" + Campaign + "&utm_content=" + content;
        }

        // This tool's paid version ("See Pro" buttons).
        public static string ProUrl => StoreUrl(Campaign, "upgrade");

        // The all-5-tools bundle ("All 5 tools bundle" button, free edition only).
        public static string BundleUrl => (!L.Ja ? UrlBundle.en : UrlBundle.ja) + "?utm_source=tool&utm_medium=app&utm_campaign=" + Campaign + "&utm_content=bundle";

        // What the upgrade box shows. null = no box (Pro edition, or nothing the Pro edition could fix).
        internal class Upgrade { public string sale, head, getFull, bundle; }
        public static Upgrade UpgradeContent(int count)
        {
            if (count <= 0 || GFFixes.IsPro || string.IsNullOrEmpty(ProUrl)) return null;
            return new Upgrade
            {
                sale = InBundle && SaleNow ? "Black Friday sale" : null,
                head = L.F("{0} item(s) found. The Full version fixes them all in 1 click (Ctrl+Z to undo).", count),
                getFull = L.F("Get Full ({0})", (L.Ja) ? PriceJa : PriceEn),
                bundle = InBundle ? BundleLabel : null,
            };
        }

        static GUIStyle boxHead, bigButton;

        // Free edition only: a colored box at the top of the results with 2 big buttons (this tool's Full version / the bundle).
        public static void UpgradeBox(int count)
        {
            var c = UpgradeContent(count);
            if (c == null) return;
            if (boxHead == null)
            {
                boxHead = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13, wordWrap = true };
                bigButton = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold, wordWrap = true };
            }
            var bg = GUI.backgroundColor;
            using (var box = new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if (Event.current.type == EventType.Repaint)
                {
                    var r = box.rect; var edge = new Color(1f, .6f, .1f);
                    EditorGUI.DrawRect(r, new Color(1f, .6f, .1f, .28f));
                    EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, 2), edge); EditorGUI.DrawRect(new Rect(r.x, r.yMax - 2, r.width, 2), edge);
                    EditorGUI.DrawRect(new Rect(r.x, r.y, 2, r.height), edge); EditorGUI.DrawRect(new Rect(r.xMax - 2, r.y, 2, r.height), edge);
                }
                if (c.sale != null) GUILayout.Label(c.sale, EditorStyles.boldLabel);
                GUILayout.Label(c.head, boxHead);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUI.backgroundColor = new Color(.55f, 1f, .55f);
                    if (GUILayout.Button(c.getFull, bigButton, GUILayout.Height(34))) Application.OpenURL(ProUrl);
                    GUI.backgroundColor = bg;
                    if (c.bundle != null && GUILayout.Button(c.bundle, bigButton, GUILayout.Height(34))) Application.OpenURL(BundleUrl);
                }
            }
            GUI.backgroundColor = bg;
            EditorGUILayout.Space(2);
        }

        public static string GuideUrl(string slug) =>
            GuideBase + (L.Ja ? "" : "en/") + slug + "/?utm_source=tool&utm_medium=app&utm_campaign=" + Campaign;

        // "Learn more" button for a diagnosis item. No page = no button.
        public static void LearnMore(string slug)
        {
            if (string.IsNullOrEmpty(slug)) return;
            if (GUILayout.Button(L.T("Learn more"), GUILayout.Width(90))) Application.OpenURL(GuideUrl(slug));
        }

        // Small "Other tools" list at the bottom of the window. Tools without a URL are hidden.
        // Ask for a like on the store page (both editions). BOOTH/Jinxxy rank by orders and likes, so likes keep the tool findable.
        public static void LikeAsk()
        {
            var u = StoreUrl(Campaign, "like");
            if (string.IsNullOrEmpty(u)) return;
            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                GUILayout.Label(L.T("Did this help? A like on the store page helps other people find this tool."), EditorStyles.wordWrappedMiniLabel);
                if (GUILayout.Button(L.T("Like it on the store"), GUILayout.Width(150), GUILayout.Height(22))) Application.OpenURL(u);
            }
        }

        public static void OtherTools()
        {
            LikeAsk();
            var list = Tools.Where(t => t.id != Campaign && StoreUrl(t.id, "other-tools") != "").ToList();
            if (list.Count == 0) return;
            EditorGUILayout.Space(4);
            GUILayout.Label(L.T("Other tools"), EditorStyles.miniBoldLabel);
            foreach (var t in list)
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(L.T(t.name), EditorStyles.miniButton, GUILayout.Width(170))) Application.OpenURL(StoreUrl(t.id, "other-tools"));
                    GUILayout.Label(L.T(t.desc), EditorStyles.wordWrappedMiniLabel);
                }
        }
    }
}
