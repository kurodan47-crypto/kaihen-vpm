// Parameter Bit Saver: UI language (English / 日本語).
// Keys are the English sentences; anything missing from the table is shown in English.
// Default: Japanese if the Unity editor or the OS is Japanese, otherwise English. The switch at the top
// changes it and is remembered (shared with the other Kaihen Otasuke tools).
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ParameterBitSaver
{
    internal static class L
    {
        const string PrefKey = "KaihenOtasuke.Language";
        static int cached = -1; // -1 not read / 0 English / 1 Japanese

        public static bool Ja
        {
            get
            {
                // Read every time the cache is empty; another tool may have switched it.
                if (cached < 0)
                {
                    var v = EditorPrefs.GetString(PrefKey, "");
                    cached = v == "ja" ? 1 : v == "en" ? 0 : (DefaultJapanese() ? 1 : 0);
                }
                return cached == 1;
            }
        }

        static bool DefaultJapanese()
        {
            try
            {
                var t = typeof(Editor).Assembly.GetType("UnityEditor.LocalizationDatabase");
                var p = t?.GetProperty("currentEditorLanguage", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null && p.GetValue(null) is SystemLanguage sl && sl == SystemLanguage.Japanese) return true;
            }
            catch { }
            return Application.systemLanguage == SystemLanguage.Japanese;
        }

        public static void Set(bool ja)
        {
            EditorPrefs.SetString(PrefKey, ja ? "ja" : "en");
            cached = ja ? 1 : 0;
        }

        static readonly string[] SwitchLabels = { "English", "日本語" };

        // "English / 日本語" at the top right. Returns true when switched.
        public static bool DrawSwitch()
        {
            // follow a switch made in another Kaihen Otasuke tool
            var v = EditorPrefs.GetString(PrefKey, "");
            if (v == "ja" && cached == 0 || v == "en" && cached == 1) cached = -1;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                int cur = Ja ? 1 : 0;
                int next = GUILayout.Toolbar(cur, SwitchLabels, EditorStyles.miniButton, GUILayout.Width(130));
                if (next == cur) return false;
                Set(next == 1);
                return true;
            }
        }

        public static string T(string en) => Ja && en != null && Table.TryGetValue(en, out var ja) ? ja : en;
        public static string F(string en, params object[] args) => string.Format(T(en), args);
        public static string Sep => Ja ? "、" : ", ";

        // English -> 日本語
        static readonly Dictionary<string, string> Table = new Dictionary<string, string>
        {
            // ---- marks ----
            { "1 Unused", "①未使用" },
            { "2 Duplicate", "②重複" },
            { "3 Empty name", "③名前が空" },
            { "4 Guess", "④推測" },
            { "Not used by any animator, menu or component of this avatar.", "このアバターのどの Animator・メニュー・部品からも使われていません。" },
            { "The same name is already in Expression Parameters. This extra entry is removed.", "同じ名前が Expression Parameters にもう1つあります。この余分な方を消します。" },
            { "An entry with no name (often the blank slot left when a parameter was added in the SDK). It is removed.", "名前が空の欄です（SDK でパラメータを足したときに残る空欄など）。消します。" },
            { "Set by a Contact / PhysBone. Every viewer's PC calculates it by itself, so it often does not need to be synced (guess). Not changed automatically.",
              "Contact・PhysBone が値を入れるパラメータです。見ている人のPCでもそれぞれ計算されるので、同期しなくてよいことが多いです（推測）。自動では変えません。" },
            { "VRChat sets this parameter by itself, so it does not need to be in your parameter list (guess). Not changed automatically.",
              "VRChat が自分で値を入れるパラメータなので、一覧に入れなくてよいはずです（推測）。自動では変えません。" },
            { "Used only by objects tagged EditorOnly, which are removed at upload (guess). Not changed automatically.",
              "EditorOnly タグの物からだけ使われています。それはアップロードで消えます（推測）。自動では変えません。" },
            { "Same name as an earlier entry but a different type or sync setting. Check which one you need. Not changed automatically.",
              "前の欄と同じ名前ですが、型か同期の設定が違います。どちらが要るか確かめてください。自動では変えません。" },

            // ---- window ----
            { "Avatar", "アバター" },
            { "Analyze", "調べる" },
            { "Copy results", "結果をコピー" },
            { "Copied", "コピーしました" },
            { "Put your avatar in the scene and drag it into the Avatar field (or select it and press Analyze).", "アバターをシーンに置き、「アバター」の欄にドラッグしてください（選んでから「調べる」でも可）。" },
            { "This object has no VRC Avatar Descriptor. Pick the avatar root.", "この物には VRC Avatar Descriptor がありません。アバターの一番上を選んでください。" },
            { "Something was changed or undone. Press Analyze again to update the list.", "変更か元に戻すがありました。「調べる」をもう一度押すと一覧が新しくなります。" },
            { "Synced parameters: {0} / {1} bit (left {2})", "同期パラメータ：使用 {0} / {1} bit（残り {2}）" },
            { "Over the limit by {0} bit. The avatar cannot be uploaded like this.", "{0} bit オーバーです。このままではアップロードできません。" },
            { "Counted after the upload build (NDMF: Modular Avatar etc.). Expression Parameters {0} / Modular Avatar {1} / other tools {2}. VRCFury is not included.",
              "アップロード時の組み立て（NDMF：Modular Avatar など）のあとで数えた値です。内訳：Expression Parameters {0}・Modular Avatar {1}・ほかのツール {2}。VRCFury の分は入っていません。" },
            { "Expression Parameters {0} / Modular Avatar {1}. Parameters other tools add at upload are not included.",
              "内訳：Expression Parameters {0}・Modular Avatar {1}。ほかのツールがアップロード時に足す分は入っていません。" },
            { "Could not build a copy for counting, so the count is before the build: ", "数えるための組み立てができなかったので、組み立て前の数です：" },
            { "\"Expressions\" is not customized on the Avatar Descriptor, so VRChat does not use its Expression Parameters file.", "Avatar Descriptor の Expressions が「カスタム」になっていないので、VRChat はこの Expression Parameters を使いません。" },
            { "{0} item(s) marked 1-3: {1} -> about {2} bit", "印①②③が{0}件：{1} → 約{2} bit" },
            { "{0}. The Pro edition removes them in 1 click (Ctrl+Z to undo).", "{0}。有料版なら1クリックで外せます（Ctrl+Z で戻せます）。" },
            { "Remove marks 1-3", "印①②③を外す" },
            { " (Pro)", "（有料版）" },
            { "See Pro", "有料版を見る" },
            { "{0} item(s) found. The Full version fixes them all in 1 click (Ctrl+Z to undo).", "{0}件見つかりました。有料版なら1クリックで全部直せます（Ctrl+Zで戻せる）" },
            { "Get Full ({0})", "有料版を手に入れる（{0}）" },
            { "All 6 tools – $15 (save $16)", "6本セット 1,980円（単品合計4,500円）" },
            { "6-tool set – $15 (save $16)", "6本セット 1,980円（単品合計4,500円）" },
            { "The other 6 tools set", "ほかの6本のセット" },
            { "All tools bundle", "全部入りセット" },
            { "Turn off sync of {0} unused parameter(s) and delete {1} duplicate / empty entr(ies)? Mark 4 (guess) is not changed. Ctrl+Z undoes it.",
              "使われていない{0}個の同期をオフにし、重複・空の{1}個を消しますか？④推測の物は変えません。Ctrl+Z で戻せます。" },
            { "Remove", "外す" },
            { "Cancel", "やめる" },
            { "Put the avatar in the scene to fix it.", "直すには、アバターをシーンに置いてください。" },
            { "Nothing to remove automatically. Check the items marked 4 (guess) yourself if you still need bits.", "自動で外せる物はありません。まだ bit が足りないときは、④推測の物をご自分で確かめてください。" },
            { "Only marked ({0})", "印の付いた物だけ（{0}件）" },
            { "Show not-synced too ({0})", "同期しない物も表示（{0}件）" },
            { "Mark", "印" },
            { "Name", "名前" },
            { "Type", "型" },
            { "Sync", "同期" },
            { "Used by", "使われている所" },
            { "No parameters to show.", "表示するパラメータはありません。" },
            { "Marks: 1 Unused = found nowhere on the avatar / 2 Duplicate = same name twice / 3 Empty name. The fix turns off sync of 1 and deletes 2 and 3. 4 Guess = probably does not need sync; never changed automatically.",
              "印：①未使用＝アバターのどこにも名前が無い／②重複＝同じ名前が2つ／③名前が空。直すと①は同期をオフ、②③は消します。④推測＝同期が要らないかもしれない物。自動では変えません。" },
            { "bool = 1 bit, int / float = 8 bit. The SDK's number at upload is final.", "bool＝1bit、int・float＝8bit。最終はアップロード時の SDK の数字が正です。" },
            { "(empty)", "（空）" },
            { "On", "オン" },
            { "Off", "オフ" },
            { "Select", "選ぶ" },
            { "(nowhere)", "（どこにも無い）" },
            { "[defined in: {0}]", "［定義：{0}］" },
            { "Added at upload by another tool", "アップロード時にほかのツールが足す物" },
            { "added at upload", "アップロード時に追加" },
            { "SDK default", "SDK の初期設定" },
            { "Expressions Menu", "Expressions Menu" },
            { "MA Parameters (prefix)", "MA Parameters（接頭辞）" },
            { "MA Parameters (renamed)", "MA Parameters（名前の付け替え）" },

            // ---- report ----
            { "# Parameter Bit Saver v{0} ({1:yyyy-MM-dd HH:mm}, Unity {2})", "# Parameter Bit Saver v{0} の結果（{1:yyyy-MM-dd HH:mm}・Unity {2}）" },
            { "Avatar: {0} / {1} / {2} bit", "アバター：{0} ／ {1} / {2} bit" },

            // ---- Pro ----
            { "Nothing to fix", "直す物がありません" },
            { "[Parameter Bit Saver] Sync turned off: {0}, entries deleted: {1}. Ctrl+Z to undo.", "[Parameter Bit Saver] 同期をオフ：{0}個、消した欄：{1}個。Ctrl+Z で戻せます。" },
            { "[Parameter Bit Saver] The Expression Parameters file is shared with other avatars, so a copy was made for this avatar: {0}", "[Parameter Bit Saver] Expression Parameters のファイルがほかのアバターと共有なので、このアバター用に複製しました：{0}" },
            { "Sync off {0} / deleted {1}", "同期オフ {0}個・削除 {1}個" },

            // ---- other tools ----
            { "Did this help? A like on the store page helps other people find this tool.", "役に立ったら、お店のページで♡（スキ）を押してもらえると、ほかの人がこのツールを見つけやすくなります。" },
            { "Like it on the store", "お店で♡を押す" },
            { "Other tools", "ほかのツール" },
            { "Avatar Setup Doctor", "改変おたすけ診断" },
            { "Finds why your avatar won't upload or looks broken (pink materials, missing scripts, outfits) and explains the fix.", "アップロードできない・ピンク色・外れた部品・衣装のずれの原因を見つけ、直し方を出します。" },
            { "Shows why your avatar is Poor / Very Poor on PC and Quest and what to fix first.", "PC・Quest で Poor / Very Poor になる理由と、先に直す所を出します。" },
            { "Keeps hair and skirts moving on Quest by choosing which PhysBones fit the limits.", "上限に入る PhysBone を選び、Quest でも髪やスカートが揺れるようにします。" },
            { "Fixes a floating avatar, sinking feet and a wrong view position.", "浮く・足がめり込む・目線（View Position）のずれを直します。" },
        };
    }
}
