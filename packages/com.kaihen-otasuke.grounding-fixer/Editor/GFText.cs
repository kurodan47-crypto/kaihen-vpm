// Avatar Grounding Fixer: UI language (English / 日本語).
// Keys are the English sentences; anything missing from the table is shown in English.
// Default: Japanese if the Unity editor or the OS is Japanese, otherwise English. The switch at the top
// changes it and is remembered (shared with the other Kaihen Otasuke tools).
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GroundingFixer
{
    internal static class L
    {
        const string PrefKey = "KaihenOtasuke.Language";
        static int cached = -1; // -1 not read / 0 English / 1 Japanese

        public static bool Ja
        {
            get
            {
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
            { "This check could not be run", "この項目は調べられませんでした" },
            { "VRC Avatar Descriptor found", "VRC Avatar Descriptor がある" },
            { "No VRC Avatar Descriptor on this object", "この物に VRC Avatar Descriptor がありません" },
            { "The View Position lives in the Avatar Descriptor. Without it (or without the VRChat SDK) the view checks are skipped.", "View Position は Avatar Descriptor の中にあります。無い（または VRChat SDK が無い）と、目線の点検は飛ばします。" },
            { "Select the avatar's top object (the one with the VRC Avatar Descriptor), or install the VRChat SDK (Avatars).", "アバターの一番上（VRC Avatar Descriptor が付いた物）を選ぶか、VRChat SDK（Avatars）を入れてください。" },
            { "Avatar root is at (0,0,0), not rotated, scale 1", "アバターのルートは (0,0,0)・回転なし・スケール1" },
            { "position {0}", "位置 {0}" },
            { "rotation {0}", "回転 {0}" },
            { "scale {0}", "スケール {0}" },
            { "Avatar root is not clean: {0}", "アバターのルートが整っていません：{0}" },
            { "VRChat's guide says to place the avatar at (0,0,0) and upright. A rotated or scaled root is a common cause of a wrong height, a shifted view and floating after upload (guess: from community reports).", "VRChat の手引きでは、アバターは (0,0,0) にまっすぐ立てて置きます。ルートの回転やスケールは、アップロード後の身長・目線のずれや浮きのよくある原因です（推測：利用者の報告から）。" },
            { "The scale is not the same on all axes, which also distorts the avatar.", "スケールが軸ごとに違うので、アバターがゆがみます。" },
            { "Set the root's Position and Rotation to 0 and Scale to 1. If the root was scaled to resize the avatar, move that scale to the children first (the 1-click fix does this and keeps the size).", "ルートの Position と Rotation を0、Scale を1にします。大きさを変えるためにルートを拡大していたなら、先にその倍率を子に移します（1クリック修正はこれをして、大きさを保ちます）。" },
            { "The root has no Animator with an Avatar (rig)", "ルートに Avatar（リグ）入りの Animator がありません" },
            { "Without a Humanoid rig VRChat cannot place the feet and head, so height, view and feet go wrong.", "Humanoid のリグが無いと VRChat は足と頭の位置を決められず、身長・目線・足がずれます。" },
            { "Select the model file (FBX), set Rig > Animation Type to Humanoid, Apply, and use that Avatar in the root's Animator.", "モデルのファイル（FBX）を選び、Rig の Animation Type を Humanoid にして Apply し、その Avatar をルートの Animator に入れます。" },
            { "The rig is Generic, not Humanoid ({0})", "リグが Humanoid ではなく Generic です（{0}）" },
            { "Generic avatars get no full-body IK, so feet are not placed on the ground and the height is not calibrated.", "Generic のアバターは全身の IK が効かないので、足が地面に合わず、身長も合わせられません。" },
            { "Select the model file (FBX), set Rig > Animation Type to Humanoid and Apply. Skip this only if the avatar is not human-shaped on purpose.", "モデルのファイル（FBX）を選び、Rig の Animation Type を Humanoid にして Apply。わざと人型でないアバターのときだけ、そのままにします。" },
            { "The Humanoid rig is invalid", "Humanoid のリグが壊れています" },
            { "Unity could not map the bones, so VRChat cannot pose the avatar correctly.", "Unity がボーンを割り当てられていないので、VRChat が正しく動かせません。" },
            { "Open the model file's Rig tab, press Configure, fix the red bones and Apply.", "モデルのファイルの Rig タブで Configure を押し、赤いボーンを直して Apply。" },
            { "Humanoid rig: {0}", "Humanoid のリグ：{0}" },
            { "Armature \"{0}\": position {1}, rotation {2}, scale {3}", "Armature「{0}」：位置 {1}・回転 {2}・スケール {3}" },
            { "An unusual Armature rotation or uneven scale can make feet and view shift after upload (guess).", "Armature の珍しい回転や軸ごとに違うスケールは、アップロード後に足や目線がずれる原因になります（推測）。" },
            { "Compare with the avatar's original prefab. If you changed it by hand, put it back.", "アバターの元の Prefab と比べ、手で変えていたら戻してください。" },
            { "left foot bone {0:F3} m", "左足のボーン {0:F3} m" },
            { "right foot bone {0:F3} m", "右足のボーン {0:F3} m" },
            { "Lowest point: \"{0}\" at {1:F3} m from the ground (avatar root). ", "一番下：「{0}」が地面（アバターのルート）から {1:F3} m。" },
            { "(Could not read the mesh, so the rough bounding box was used.)", "（メッシュを読めなかったので、大まかな箱の大きさで測りました）" },
            { "Soles touch the ground ({0:+0.000;-0.000} m)", "靴底が地面に着いている（{0:+0.000;-0.000} m）" },
            { "Soles are {0:F1} cm above the ground (floating)", "靴底が地面より {0:F1} cm 上（浮いている）" },
            { "Soles are {0:F1} cm below the ground (sinking)", "靴底が地面より {0:F1} cm 下（めり込んでいる）" },
            { "The ground is the avatar root's height. If the soles are not at the root's height in the scene, the avatar tends to float or sink by the same amount in VRChat (guess: from community reports; heels and platform shoes make this common).", "地面＝アバターのルートの高さです。シーンで靴底がルートの高さに無いと、VRChat でもその分だけ浮いたりめり込んだりしやすくなります（推測：利用者の報告から。ヒールや厚底の靴でよく起きます）。" },
            { "Move the Armature up or down until the soles touch y = 0, or use the 1-click fix. Check that only the shoes, not hair or a skirt, are the lowest point.", "靴底が y = 0 に着くまで Armature を上下に動かすか、1クリック修正を使います。一番下が髪やスカートではなく靴であることも確かめてください。" },
            { "View Position is between the eyes", "View Position は目の間にある" },
            { "View Position is {0:F1} cm away from between the eyes (up {1:+0.0;-0.0} / forward {2:+0.0;-0.0} / side {3:+0.0;-0.0} cm)", "View Position が目の間から {0:F1} cm ずれています（上下 {1:+0.0;-0.0} ／ 前後 {2:+0.0;-0.0} ／ 左右 {3:+0.0;-0.0} cm）" },
            { "VRChat's guide says to put the View Position between the avatar's eyes. It is your camera, and it also sets the avatar's height (eye height), so a wrong value makes you see from the wrong place and can change your size.", "VRChat の手引きでは、View Position はアバターの目の間に置きます。これはカメラの位置で、アバターの身長（目の高さ）も決めるので、ずれると違う所から見え、大きさも変わります。" },
            { "In the Avatar Descriptor, press Edit under View and drag the point between the eyes, slightly in front. If the head is very large, put it where a normal-size head's eyes would be (VRChat's guide: a big head can lift the feet when looking up or down).", "Avatar Descriptor の View の Edit を押し、点を目の間の少し前に動かします。頭がとても大きいときは、普通の大きさの頭なら目がある所に置きます（VRChat の手引き：頭が大きいと、上下を見たときに足が浮くことがある）。" },
            { "No eye bones. View Position is {0:F1} cm above the Head bone", "目のボーンがありません。View Position は Head のボーンより {0:F1} cm 上" },
            { "Without eye bones the tool cannot check exactly. It looks plausible.", "目のボーンが無いので正確には調べられませんが、おかしくはなさそうです。" },
            { "Check in the scene that the View Position (gray ball in Edit mode) is between the eyes.", "シーンで View Position（Edit のときの灰色の玉）が目の間にあるか見てください。" },
            { "The View Position should be between the eyes, which is a little above the Head bone. Below the head bone or far above it, your view and height will be wrong.", "View Position は目の間＝Head のボーンの少し上に置きます。Head より下や、ずっと上だと、目線と身長がずれます。" },
            { "In the Avatar Descriptor, press Edit under View and drag the point between the eyes, slightly in front.", "Avatar Descriptor の View の Edit を押し、点を目の間の少し前に動かします。" },
            { "View Position is at or below the ground ({0:F2} m)", "View Position が地面かそれより下にあります（{0:F2} m）" },
            { "The eye height comes from the View Position. At the ground, the avatar becomes tiny or the view ends up on the floor.", "目の高さは View Position で決まります。地面にあると、アバターがとても小さくなるか、目線が床になります。" },
            { "Set the View Position between the eyes (Avatar Descriptor > View > Edit).", "View Position を目の間に置いてください（Avatar Descriptor ＞ View ＞ Edit）。" },
            { "Eye height (from the View Position): {0:F2} m", "目の高さ（View Position から）：{0:F2} m" },
            { "VRChat's guide says avatars work best about 0.5-5 m tall. Very small or very large avatars behave oddly (floating, odd IK).", "VRChat の手引きでは、アバターは身長およそ0.5〜5mでいちばんよく動きます。とても小さい・大きいアバターは、浮く・IK がおかしいなどが起きます。" },
            { "Check the root and Armature scale and the model's import Scale Factor. Compare with a 1 m cube in the scene.", "ルートと Armature のスケール、モデルのインポートの Scale Factor を確かめ、シーンに置いた1mの箱と比べてください。" },
            { "Hips height is unusual: {0:F2} m ({1:P0} of eye height)", "腰（Hips）の高さが極端です：{0:F2} m（目の高さの {1:P0}）" },
            { "Very short or very long legs compared to the eye height often make the avatar float, crouch or sink in VRChat (guess: from community reports). It can also mean the View Position or the rig is wrong.", "目の高さに比べて脚がとても短い・長いと、VRChat で浮く・かがむ・めり込むことがよくあります（推測：利用者の報告から）。View Position やリグがずれているサインのこともあります。" },
            { "First check the View Position and the Humanoid rig. If the proportions are intended (chibi, tall heels), test in VRChat and adjust the View Position slightly.", "まず View Position と Humanoid のリグを確かめます。わざとの体形（ちびキャラ・高いヒール）なら、VRChat で試して View Position を少し動かします。" },
            { "Scale Factor {0}", "Scale Factor {0}" },
            { "Convert Units off", "Convert Units がオフ" },
            { "Model import scale is default ({0})", "モデルのインポートの大きさは初期のまま（{0}）" },
            { "Model import settings changed: {0}", "モデルのインポート設定が変わっています：{0}" },
            { "Changing the import scale after setting up the avatar resizes the body but not the View Position, so the view and feet shift (guess).", "アバターを作った後にインポートの大きさを変えると、体は変わっても View Position は変わらないので、目線や足がずれます（推測）。" },
            { "If the avatar looked right before, put Scale Factor back to 1 and Convert Units on in the model file's Model tab. If you changed it on purpose, re-check the View Position.", "前は正しく見えていたなら、モデルのファイルの Model タブで Scale Factor を1、Convert Units をオンに戻します。わざと変えたなら、View Position を確かめ直してください。" },
            { "Custom locomotion (Base layer): {0}", "歩きのアニメを入れ替えています（Base レイヤー）：{0}" },
            { "A custom walking/standing controller can change how high the avatar stands (guess).", "入れ替えた歩き・立ちのアニメで、立つ高さが変わることがあります（推測）。" },
            { "If the avatar floats only while moving or standing still, test with the default Base layer (tick Default in the Avatar Descriptor).", "動くときや止まっているときだけ浮くなら、Base レイヤーを初期のものに戻して試してください（Avatar Descriptor で Default にする）。" },
            { "Custom locomotion moves the body height a lot: {0}", "歩きのアニメが体の高さを大きく動かします：{0}" },
            { "These animations raise or lower the body (RootT.y). Avatars often float or sink only in some poses because of this (guess).", "これらのアニメは体を上下させます（RootT.y）。そのせいで、ある姿勢のときだけ浮く・めり込むことがよくあります（推測）。" },
            { "Test with the default Base layer (tick Default in the Avatar Descriptor). If that fixes it, replace or fix the locomotion animations.", "Base レイヤーを初期のものに戻して試します（Avatar Descriptor で Default にする）。それで直るなら、歩きのアニメを替えるか直します。" },
            { "Fix", "要対応" },
            { "Warning", "注意" },
            { "Info", "参考" },
            { "# Avatar Grounding Fixer v{0} ({1:yyyy-MM-dd HH:mm}, Unity {2}) - {3}", "# Avatar Grounding Fixer v{0} の結果（{1:yyyy-MM-dd HH:mm}・Unity {2}）- {3}" },
            { "[{0}] {1}: {2}", "[{0}] {1}：{2}" },
            { " (guess)", "（推測）" },
            { "  Why: ", "  なぜ：" },
            { "  How to fix: ", "  直し方：" },
            { "Avatar", "アバター" },
            { "Root", "ルート" },
            { "Rig", "リグ" },
            { "Ground", "地面" },
            { "View Position", "目線（View Position）" },
            { "Height", "身長" },
            { "Import", "インポート" },
            { "Animation", "アニメ" },
            { "Put View Position between the eyes", "View Position を目の間にする" },
            { "Clean up the root (keeps the size)", "ルートを整える（大きさはそのまま）" },
            { "Move soles to the ground", "靴底を地面に合わせる" },
            { "Diagnose", "診断する" },
            { "Copy results", "結果をコピー" },
            { "Copied", "コピーしました" },
            { "Put your avatar in the scene and drag it into the Avatar field (or select it and press Diagnose).", "アバターをシーンに置き、「アバター」の欄にドラッグしてください（選んでから「診断する」でも可）。" },
            { "No grounding problems found.", "浮き・めり込み・目線の問題は見つかりませんでした。" },
            { "No big grounding problems. {0} small note(s) below.", "大きな問題はありません。下に参考が{0}件あります。" },
            { "{0} to fix, {1} warning(s)", "要対応 {0}件・注意 {1}件" },
            { "Duplicate the avatar first (the copy is fixed, the original is hidden)", "先にアバターを複製する（複製を直し、元は非表示）" },
            { "Fix all ({0}) - one Ctrl+Z undoes everything", "まとめて直す（{0}件）- Ctrl+Z 1回で全部戻ります" },
            { "{0} of these can be fixed in 1 click with the Pro edition (Ctrl+Z to undo).", "このうち{0}件は、有料版なら1クリックで直せます（Ctrl+Z で戻せます）。" },
            { "See Pro", "有料版を見る" },
            { "{0} item(s) found. The Full version fixes them all in 1 click (Ctrl+Z to undo).", "{0}件見つかりました。有料版なら1クリックで全部直せます（Ctrl+Zで戻せる）" },
            { "Get Full ({0})", "有料版を手に入れる（{0}）" },
            { "All 6 tools – $15 (save $16)", "6本セット 1,980円（単品合計4,500円）" },
            { "6-tool set – $15 (save $16)", "6本セット 1,980円（単品合計4,500円）" },
            { "The other 6 tools set", "ほかの6本のセット" },
            { "All 5 tools bundle ($15)", "5本全部入りセット（1,980円）" },
            { "Show OK items too ({0})", "OK の項目も表示（{0}件）" },
            { "\"(guess)\" = a common cause from community reports, not stated in VRChat's documentation. Always test in VRChat after uploading.", "「（推測）」＝利用者の報告でよくある原因で、VRChat の公式ドキュメントには書かれていない物です。アップロード後は必ず VRChat で試してください。" },
            { "[{0}] {1}", "[{0}] {1}" },
            { "Why: ", "なぜ：" },
            { "How to fix: ", "直し方：" },
            { "Select", "選ぶ" },
            { " (Pro)", "（有料版）" },
            { "(The original avatar was hidden.)", "（元のアバターは非表示にしました）" },
            { "Root cleaned up", "ルートを整えました" },
            { "Ground: no Armature found, skipped", "地面：Armature が見つからないので飛ばしました" },
            { "Measured on a copy in VRChat's standing pose", "VRChat の立ちポーズにした写しで測りました" },
            { "Measured on a copy in the scene pose (VRChat's standing animation was not found)", "シーンのポーズの写しで測りました（VRChat の立ちアニメが見つかりません）" },
            { ", built like an upload (Modular Avatar / NDMF)", "（アップロードと同じ組み立て：Modular Avatar／NDMF）" },
            { "Lowest point: \"{0}\" at {1:+0.000;-0.000} m from the ground (avatar root). ", "一番下：「{0}」が地面（アバターのルート）から {1:+0.000;-0.000} m。" },
            { "In the scene (not animated) it is {0:+0.000;-0.000} m, but the scene pose is not what VRChat shows. ", "シーン（アニメなし）では {0:+0.000;-0.000} m ですが、シーンのポーズは VRChat での見え方と違います。" },
            { "Soles touch the ground in game ({0:+0.000;-0.000} m)", "ゲーム内で靴底が地面に着いている（{0:+0.000;-0.000} m）" },
            { "Soles are {0:F1} cm above the ground in game (floating)", "ゲーム内で靴底が地面より {0:F1} cm 上（浮いている）" },
            { "Soles are {0:F1} cm below the ground in game (sinking)", "ゲーム内で靴底が地面より {0:F1} cm 下（めり込んでいる）" },
            { "In game the Humanoid rig places the hips, so the height comes from the rig (Avatar) and how the outfits sit on the body. Moving the Armature in the scene does not change it.", "ゲーム内では Humanoid のリグが腰の位置を決めるので、高さはリグ（Avatar）と、衣装が体にどう付いているかで決まります。シーンで Armature を動かしても変わりません。" },
            { "Use the 1-click fix: it makes a copy of the Humanoid Avatar with the hips height adjusted and sets it in the Animator (the scene does not move). By hand: in the model file's Rig > Configure, move the Hips by the same amount, or fix the shoes' position in the outfit. Check that only the shoes, not hair or a skirt, are the lowest point.", "1クリック修正を使います：腰の高さを合わせた Humanoid の Avatar の写しを作り、Animator に入れます（シーンは動きません）。手で直すなら、モデルの Rig > Configure で Hips を同じだけ動かすか、衣装の靴の位置を直します。一番下が髪やスカートではなく靴であることも確かめてください。" },
            { "Ground: no valid Humanoid rig, skipped", "地面：正しい Humanoid のリグが無いので飛ばしました" },
            { "Ground: could not rebuild the rig, skipped", "地面：リグを作り直せなかったので飛ばしました" },
            { "Ground: could not improve it, left as it was", "地面：良くならなかったので、元のままにしました" },
            { "Measuring in the standing pose...", "立ちポーズで測っています…" },
            { "Soles in game {0:+0.0;-0.0} cm -> {1:+0.0;-0.0} cm (Humanoid Avatar adjusted: {2})", "ゲーム内の靴底 {0:+0.0;-0.0} cm → {1:+0.0;-0.0} cm（Humanoid の Avatar を調整：{2}）" },
            { "Armature moved {0:+0.0;-0.0} cm", "Armature を {0:+0.0;-0.0} cm 動かしました" },
            { "View: no eye bones, skipped", "目線：目のボーンが無いので飛ばしました" },
            { "View Position set between the eyes", "View Position を目の間にしました" },
            { "Learn more", "くわしく" },
            { "Did this help? A like on the store page helps other people find this tool.", "役に立ったら、お店のページで♡（スキ）を押してもらえると、ほかの人がこのツールを見つけやすくなります。" },
            { "Like it on the store", "お店で♡を押す" },
            { "Other tools", "ほかのツール" },
            { "Avatar Setup Doctor", "改変おたすけ診断" },
            { "Finds why your avatar won't upload or looks broken (pink materials, missing scripts, outfits) and explains the fix.", "アップロードできない・ピンク色・外れた部品・衣装のずれの原因を見つけ、直し方を出します。" },
            { "Shows why your avatar is Poor / Very Poor on PC and Quest and what to fix first.", "PC・Quest で Poor / Very Poor になる理由と、先に直す所を出します。" },
            { "Keeps hair and skirts moving on Quest by choosing which PhysBones fit the limits.", "上限に入る PhysBone を選び、Quest でも髪やスカートが揺れるようにします。" },
        };
    }
}
