# Kaihen Otasuke Tools (VPM)

Free Unity editor tools for VRChat avatars. Install them with the VRChat Creator Companion (VCC).

- **Avatar Grounding Fixer (Free)** - avatar floating, feet sinking into the floor, wrong eye height
- **Parameter Bit Saver (Free)** - "too many synced parameters" / over 256 bits

[日本語は下にあります](#日本語)

---

## Why is my VRChat avatar floating or sinking into the floor?

Usually the avatar's feet do not reach the ground in VRChat's own standing pose, even if they look right in the Unity scene.
Common causes are a moved, rotated or scaled avatar root, the Humanoid rig settings, model import settings, or the walking animation.
Changing numbers in the scene often does not change anything in game, so measure in the in-game pose first.

### What Avatar Grounding Fixer (Free) shows

- How far the soles are from the ground **in game** (measured on a copy in VRChat's standing pose; built like an upload when Modular Avatar / NDMF is installed)
- Avatar root position / rotation / scale, Humanoid rig, model import settings, locomotion animation
- View Position compared with the eyes, and the avatar's height
- Why each problem happens and how to fix it. Items marked "(guess)" are common causes from community reports, not stated in VRChat's documentation.

Open it from **Tools > Avatar Grounding Fixer**, put your avatar in the field and press **Diagnose**.

## Why is my view (eye height) wrong in VRChat?

The camera in VRChat is placed at the avatar's View Position, not at the eyes of the model.
If the View Position is far from the eyes, or the avatar itself floats or sinks, your view feels too high or too low.
Avatar Grounding Fixer (Free) shows the distance between the View Position and the eyes.

## Why can't I upload my avatar: "too many synced parameters" (over 256 bits)?

VRChat limits synced Expression Parameters to 256 bits per avatar (Bool = 1 bit, Int and Float = 8 bits each).
Avatar gimmicks add parameters, and some of them end up unused, duplicated, empty, or synced when they do not need to be.
Finding those entries is usually enough to get back under the limit.

### What Parameter Bit Saver (Free) shows

- The bits in use, counted after the same build step as upload (Modular Avatar and other NDMF tools; VRCFury changes are not included)
- For every parameter: type, bits, sync, and where it is used (FX and other animators, Expressions Menu, MA Parameters / MA Menu Item, Contact / PhysBone)
- Marks: **Unused** (name found nowhere on the avatar), **Duplicate**, **Empty name**, and **Guess** (probably does not need sync; never changed automatically)

Open it from **Tools > Parameter Bit Saver**. The avatar in the scene is filled in. Press **Analyze** after changes.
The SDK's number at upload is final. Parameters used only from outside (OSC apps, VRCFury parameters made at upload) may look unused; check before changing them.

---

## Add to VCC

1. Open this page and press **Add to VCC**: https://kurodan47-crypto.github.io/kaihen-vpm/
   (or open this link: `vcc://vpm/addRepo?url=https%3A%2F%2Fkurodan47-crypto.github.io%2Fkaihen-vpm%2Findex.json`)
2. Or add it by hand: VCC > **Settings** > **Packages** > **Add Repository**, paste
   `https://kurodan47-crypto.github.io/kaihen-vpm/index.json` and press **Add**.
3. In VCC, open your avatar project with **Manage Project** and add **Avatar Grounding Fixer (Free)** and/or **Parameter Bit Saver (Free)**.

Requirements: Unity 2022.3 with the VRChat SDK (Avatars). Tested in Unity 2022.3.22f1 with VRChat SDK 3.10.5.

**If you imported the .unitypackage version before**, delete `Assets/GroundingFixer` or `Assets/ParameterBitSaver` first, so the tool is not in the project twice.
If you have the paid version, you do not need this package.

## Fix in 1 click (paid version)

The free editions find and explain the problems. The paid versions add a 1-click fix (one Ctrl+Z / Cmd+Z undoes everything).

| Tool | What the paid version fixes | Jinxxy | BOOTH |
|---|---|---|---|
| Avatar Grounding Fixer | Cleans up the root (keeps the size), puts the soles on the ground in game through an adjusted copy of the Humanoid Avatar (the scene does not move), puts the View Position between the eyes | [Jinxxy](https://jinxxy.com/kurodan/avatar-grounding-fixer) | [BOOTH](https://kaihen-otasuke.booth.pm/items/9063228) |
| Parameter Bit Saver | Turns sync off for unused parameters (MA Parameters: Local only), deletes duplicate and empty entries. If the Expression Parameters file is shared with another avatar, a copy is made for this avatar only | [Jinxxy](https://jinxxy.com/kurodan/parameter-bit-saver) | [BOOTH](https://kaihen-otasuke.booth.pm/items/9114323) |

Always test in VRChat after uploading.

## License

Free to use. You may modify the tools for your own use. Redistribution and selling are not allowed. See [LICENSE.md](LICENSE.md).

---

## 日本語

VRChat のアバター向けの、無料の Unity エディタ拡張です。VCC（VRChat Creator Companion）から入れられます。

### VRChat でアバターが浮く・足が床にめり込むのはなぜ？

多くの場合、Unity のシーンでは合って見えても、VRChat の立ちポーズでは靴底が地面に合っていません。
よくある原因は、アバターのルートの位置・回転・大きさのずれ、Humanoid の設定、モデルのインポート設定、歩きのアニメーションです。
シーンの数字を変えてもゲームでは変わらないことが多いので、まずゲームと同じポーズで測ります。

**Avatar Grounding Fixer（無料版）で分かること**
- ゲーム内での靴底と地面の距離（VRChat の立ちポーズにした写しで測る。Modular Avatar／NDMF があればアップロードと同じ組み立てで測る）
- アバターのルート（位置・回転・大きさ）／Humanoid の設定／モデルのインポート設定／歩きのアニメーション
- View Position と目の位置・身長
- それぞれの原因と直し方。「（推測）」の項目は利用者の報告でよくある原因で、VRChat の公式ドキュメントには書かれていない物です

メニュー「Tools > Avatar Grounding Fixer」を開き、アバターを入れて「診断する」。

### VRChat で目線（目の高さ）がずれるのはなぜ？

VRChat のカメラは、モデルの目ではなく、アバターの View Position に置かれます。
View Position が目から離れている、またはアバター自体が浮いている・沈んでいると、目線が高すぎたり低すぎたりします。
Avatar Grounding Fixer（無料版）で、View Position と目の距離が分かります。

### 「同期パラメータが多すぎる（256bit を超える）」でアップロードできないのはなぜ？

VRChat では、同期する Expression Parameters はアバター1体で256bitまでです（Bool＝1bit、Int・Float＝各8bit）。
ギミックを足すとパラメータが増え、使われていない物・重複・名前が空の物・同期しなくてよい物が混ざります。
それを見つけるだけで、たいてい上限の内側に戻せます。

**Parameter Bit Saver（無料版）で分かること**
- 使っている bit 数（アップロードと同じ組み立て＝Modular Avatar などの NDMF ツールのあとで数える。VRCFury の変更は含まない）
- パラメータごとの 型・bit・同期・どこから使われているか（FX などの Animator・Expressions Menu・MA Parameters／MA Menu Item・Contact／PhysBone）
- 印：①未使用（アバターのどこにも名前が無い）②重複 ③名前が空 ④推測（同期が要らないかもしれない物。自動では変えません）

メニュー「Tools > Parameter Bit Saver」を開くと、シーンのアバターが自動で入ります。変更したあとは「調べる」。
アップロード時の SDK の数字が最終です。外からだけ使うパラメータ（OSC アプリ、アップロード時に VRCFury が作る物）は未使用に見えることがあるので、確かめてから変えてください。

### VCC に入れる

1. https://kurodan47-crypto.github.io/kaihen-vpm/ を開いて「Add to VCC」を押す
2. または手で：VCC の **Settings** > **Packages** > **Add Repository** に
   `https://kurodan47-crypto.github.io/kaihen-vpm/index.json` を貼って **Add**
3. VCC でアバターのプロジェクトを **Manage Project** で開き、**Avatar Grounding Fixer (Free)**・**Parameter Bit Saver (Free)** を追加

動作環境：Unity 2022.3 ＋ VRChat SDK（Avatars）。Unity 2022.3.22f1 と VRChat SDK 3.10.5 で動作を確かめています。

**前に .unitypackage 版を入れた場合**は、先に `Assets/GroundingFixer` または `Assets/ParameterBitSaver` を消してください（同じ道具が2つ入らないように）。
有料版をお持ちの方は、このパッケージは要りません。

### 1クリックで直す（有料版）

無料版は、問題を見つけて説明します。有料版は1クリックで直せます（Ctrl+Z／Cmd+Z 1回で全部戻せます）。

- **Avatar Grounding Fixer**：ルートを整える（大きさはそのまま）／Humanoid の Avatar を調整した写しでゲーム内の靴底を地面に合わせる（シーンのアバターは動きません）／View Position を目の間に
  [BOOTH](https://kaihen-otasuke.booth.pm/items/9063228) ・ [Jinxxy](https://jinxxy.com/kurodan/avatar-grounding-fixer)
- **Parameter Bit Saver**：使われていない物は同期をオフ（MA Parameters は Local only）、重複と空の欄は消す。Expression Parameters のファイルをほかのアバターも使っているときは、このアバター専用の写しを作ります
  [BOOTH](https://kaihen-otasuke.booth.pm/items/9114323) ・ [Jinxxy](https://jinxxy.com/kurodan/parameter-bit-saver)

アップロードしたあとは、必ず VRChat で確かめてください。

### ライセンス

無料で使えます。自分で使うための改変は自由です。再配布と販売は禁止です。詳しくは [LICENSE.md](LICENSE.md)。
