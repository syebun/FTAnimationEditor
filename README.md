# Face Tracking Animation Editor (テンプレート)

アバターのフェイストラッキング用 AnimationClip を **一括作成** / **一括編集** する Unity Editor 拡張です。

- メニュー: `Tools > syebun > Face Tracking Animation Editor`
- 対応: Unity 2022.3 (VRChat SDK には依存しません)
- Editor 専用アセンブリ (`Syebun.FaceTrackingAnimationEditor.Editor`) なので、ビルド・アップロードには含まれません

## 使い方

1. ウィンドウを開き、**プロファイル** の「新規作成」でプロファイルアセットを作る
2. **アバタールート** にシーン上のアバターを指定
3. **マッピング** タブ
   - 規格（Unified Blendshapes / ARKit 52）を選ぶ
   - 「規格から初期化」でパラメータ一覧を作成 → 「自動マッチング」でシェイプを自動で割り当てる
   - 「自動マッチングの対象メッシュ」でチェックしたメッシュ（複数可）だけから探す。
     設定はプロファイルに保存され、テンプレート生成タブの「シェイプをマッピングに追加」と F_Default の作り直しにも使われる。
     初めてアバターを指定したプロファイルは全メッシュを選択した状態で始まる
   - 足りない・違うところはプルダウンで手動修正（⚠ はアバターに存在しないシェイプ）
   - 「+ 現在値から追加」で、シーン上のアバターで表情を作っておくと、対象メッシュで 0 以外になっているシェイプキーをその値のウェイトでまとめて追加できる（既にあるものはウェイトを更新。負の値は除外）
4. **デフォルト状態** タブ
   - テンプレートのニュートラルクリップ（`Eye_Closed_Neutral_Left`、`Brow_Down_Left 0` など）ごとに 1 枠、デフォルト状態のシェイプキーと値を設定する
   - 枠は「ニュートラルクリップ」のプルダウンから追加（「すべて追加」で全部）。候補はテンプレートの BlendTree から自動で見つける
     （ブレンドシェイプが全部 0 で、BlendTree の子として他のクリップと並んでいるクリップ）
   - テンプレート生成時、ニュートラルクリップには設定値が入り、同じ BlendTree でそれを共有するクリップには 0 が入る
     （例: `Eye_Closed_Neutral_Left` の枠 → `Eye_Closed_Left` / `Eye_Closed_Squint_Left` / `Eye_Wide_Left` / `Eye_Open_Squint_Left` で共有）。
     共有するクリップ自身がそのシェイプを動かしている場合は、そちらの値を優先
   - 「+ 現在値から追加」で、シーン上のアバターで作ったデフォルト状態をそのまま取り込める
5. **テンプレート生成** タブ（メインの出力）
   - 「テンプレート Prefab」に Prefab アセットをドラッグ＆ドロップ（または ◎ から選択）する（既定: `Assets/Syebun/9b_addFacials/FaceTracking/MA_UE_VRCFT_9b.prefab`）。
     フォルダの指定は不要で、「基準フォルダ（自動）」は解析結果から決まる
   - 「テンプレートのシェイプをマッピングに追加」で、テンプレートが使う UB 以外のシェイプ（`LipFunnel`, `TongueOutStep1` など）もマッピングに入れる
   - 「テンプレートから生成」で、ブレンドシェイプのクリップをツールで変換したものに置き換えた Prefab 一式を出力
   - 「表情リセット用クリップのみ生成」で、F_Default だけをアバターの現在のシェイプキーの値で作り直す（出力先は通常の生成と同じ。生成済みの Prefab はそのまま新しい値を使う）。
     テンプレートに表情リセット用クリップが無い場合は、対象メッシュの全シェイプの現在値で `<出力先>/Animations/<名前>.anim` を新規作成する
6. **クリップ生成** タブ（パラメータごとの単純なクリップが欲しいとき）
   - 出力先・命名規則・オプションを設定し「一括生成」
   - 既存クリップは中身だけ差し替えるので、BlendTree 等からの参照（GUID）は切れません
7. **一括編集** タブ
   - クリップ / フォルダをドロップ（または「選択中から追加」）
   - 操作を積んで「一括適用」（Ctrl+Z で戻せます）

## 自動マッチングの規格

既定の規格は [Unified Blendshapes](https://docs.vrcft.io/docs/tutorial-avatars/tutorial-avatars-extras/unified-blendshapes)（VRCFaceTracking）のベースシェイプ 98 個です。
パラメータ名は UB のシェイプ名そのもの（例: `EyeClosedLeft`, `MouthCornerPullRight`, `TongueOut`）。

自動マッチングは **UB 名を常に最優先** で探します。候補名ごとに次の判定を順に試し、最初に見つかったものを割り当てます。

1. 完全一致 → 2. 大小無視 → 3. 記号無視 (`Eye_Closed_Left`) → 4. 左右略記 (`EyeClosed_L`)

UB 名が（表記ゆれも含めて）見つからない場合に限り、予備候補の ARKit 名（`eyeBlinkLeft` など）を同じ手順で探します。
不要なら `Standards/UnifiedBlendShapesStandard.cs` の `arkitSided` / `arkitShared` 引数を消してください。
公式注記で未使用とされている SoftPalateClose / ThroatSwallow / NeckFlexRight / NeckFlexLeft は含めていません。

## テンプレート生成のしくみ

テンプレート（例: Jerry's Face Tracking Templates を元にした `MA_UE_VRCFT_9b`）のクリップを「どのシェイプをいくつにするか」のレシピとして読み、
シェイプ名をプロファイルのマッピングでアバターの実シェイプに置き換えます。

1. テンプレート Prefab の全コンポーネントから AnimatorController の参照を集める（MA / VRCFury などの型に依存しない）
2. ブレンドシェイプを動かすクリップを変換して出力
   - 値 = テンプレートの値 × ウェイト / 100。キーのタイミングはテンプレートのまま
   - ブレンドシェイプ以外のカーブはそのままコピー
   - 表情リセット用クリップ（既定 `F_Default`。「表情を無効化」で使われる）は、生成時点の対象メッシュの
     現在のシェイプキーの値で更新・追加して作り直す。対象メッシュ以外のバインディングはテンプレートのまま。
     アバター未指定なら警告を出してテンプレートの値のまま。クリップ名はテンプレート生成タブで変更でき、空欄で無効
   - マッピングが無い / 未割当のシェイプは「未割当シェイプ」設定に従う（既定: そのまま残す）。マッピングを無効にしたシェイプは削除
3. そのクリップを使うコントローラーだけをコピーし、クリップ参照を差し替える（目の回転など、ブレンドシェイプを使わないものはテンプレートのまま共有）
4. 「FX を共通／目周り／口周りに分割」がオンなら、そのコントローラーを 3 つに分ける（下記）
5. Prefab をコピーし、コントローラー参照を差し替える

### FX の共通／目周り／口周り分割

- `…_Common.controller`：共通部分（状態管理・表情無効化・トラッキング値のスムージング／感度）。テンプレートのコピーから目周り・口周りを取り除いたもの
- `…_Eye.controller`：目周り（目・眉・瞳孔）を動かす BlendTree だけ
- `…_Mouth.controller`：口周り（口・唇・顎・舌・頬・鼻）を動かす BlendTree だけ
- 生成 Prefab では、ルートの Merge Animator が共通側を参照し、目周り・口周り用の Merge Animator を持つ子オブジェクトが追加される
- 目周り・口周りは共通側が計算するパラメータで動くため、共通側は常に必要（目周りだけ・口周りだけを外すことはできる）
- 部位はテンプレート側のシェイプ名の接頭辞で判定（既定: `Eye`, `Brow` → 目周り、それ以外 → 口周り）。
  「重みのパラメータ」ではなく「実際に動かすシェイプ」で判定するので、口の値で眉を動かす Brow Angry などは目周りに入る
  （同じシェイプを別レイヤーで動かすと後ろのレイヤーで上書きされるため）
- 複数の部位が混在する Direct BlendTree は子単位で分け、空になった BlendTree は共通側から消す。
  混在する 1D / 2D BlendTree は分けられないので共通側に残して警告
- 別ファイル（テンプレートの共有コントローラーなど）の BlendTree は書き換えず、共通側に複製してから書き換える（テンプレート本体は変更しない）

出力は `<出力先>/<アバタールート名>/` の中に作ります（フォルダが無ければ新規作成。アバタールートの指定が必要です）。
以下の `<出力先>` はこの `<出力先>/<アバタールート名>` を指します。
出力はテンプレートの基準フォルダからの相対構成を保ちます（例: `<出力先>/Animations/Eye Blendshapes/Unified Expressions/Eye_Closed_Left.anim`）。
基準フォルダは、Prefab と置き換え対象のクリップ・コントローラー（Assets / Packages 配下）に共通する最も深いフォルダとして自動で決まります
（`MA_UE_VRCFT_9b` なら `Assets/Syebun/9b_addFacials/FaceTracking`）。共通フォルダが `Assets`・`Packages` 直下まで遡る（または両方にまたがる）場合は Prefab のあるフォルダを基準にし、
その外にあるアセットは `<出力先>/Animations/External`・`Animators/External` に出力します。
再生成しても Prefab / コントローラー / クリップの GUID は変わらないので、アバターに置いた Prefab はそのまま使えます。
出力先をテンプレートのフォルダ内にすることはできません（テンプレートを上書きしないため）。

テンプレート Prefab はプロファイルごとに切り替えられ、最後に選んだ Prefab が新規プロファイルの既定値になります。
旧形式（大本のフォルダ + Prefab 名）のプロファイルは、開いたときに自動で Prefab 指定に移行します。

## 生成されるクリップ（クリップ生成タブ）

| 値域 | 生成されるクリップ |
| --- | --- |
| Unidirectional (0〜1) | `FT_{Param}`, `FT_{Param}_Zero` |
| Bidirectional (-1〜1) | `FT_{Param}`, `FT_{Param}_Neg`, `FT_{Param}_Zero` |

接頭辞・接尾辞はプロファイルで変更できます。

## フォルダ構成

```
FaceTrackingAnimationEditor/
└─ Editor/
   ├─ Core/                     … UI に依存しない処理（ここだけでスクリプトからも使える）
   │  ├─ Data/                  … 保存されるデータ（プロファイル・マッピング・命名規則・設定）
   │  ├─ Standards/             … 規格（パラメータ一覧と候補シェイプ名）
   │  ├─ Matching/              … アバターのシェイプ収集と自動マッチング
   │  ├─ Generation/            … マッピング → 設計図(ClipBlueprint) → .anim 書き出し
   │  ├─ Templates/             … テンプレート Prefab の解析・クリップ変換・一式生成
   │  └─ Editing/               … 既存クリップへの一括編集
   │     └─ Operations/         … 個々の編集操作
   ├─ UI/                       … EditorWindow と共有コンテキスト
   │  └─ Tabs/                  … 各タブ
   └─ Utility/                  … 汎用ヘルパー
```

処理の流れ:

```
IFaceTrackingStandard ──(初期化/自動マッチング)──▶ FaceTrackingProfile.mappings
                                                     │
                                      IClipGenerator │ CreateBlueprints
                                                     ▼
                                              ClipBlueprint ──ClipAssetWriter──▶ .anim

AnimationClip[] ──BatchClipEditor──▶ IClipOperation × N（順番に適用）
```

## 拡張のしかた

ほとんどの拡張ポイントは **インターフェースを実装したクラスを追加するだけ** で自動的に UI に出ます
（`TypeCache` で自動収集。public な引数なしコンストラクタが必要）。
自動収集の対象は、このツールのアセンブリ（`Assets/Syebun/FaceTrackingAnimationEditor` 配下）にあるクラスだけです。拡張クラスも配下に置いてください。

このツールは `Assets/Syebun/FaceTrackingAnimationEditor` 配下のコードと、Unity / .NET の標準機能だけで動きます。
asmdef は `overrideReferences: true`（外部 DLL を参照しない）にしてあり、VRChat SDK・Modular Avatar などの型も使いません
（Modular Avatar の Merge Animator などは型に依存しない汎用処理で扱います）。

| やりたいこと | 実装するもの | 参考 |
| --- | --- | --- |
| 規格を追加 | `FaceTrackingStandardBase` を継承 | `Standards/UnifiedBlendShapesStandard.cs` |
| 自動マッチングの判定を追加 | `IBlendShapeMatchStrategy` | `Matching/BuiltInMatchStrategies.cs` |
| クリップの作り方を追加 | `IClipGenerator` | `Generation/BlendShapeClipGenerator.cs` |
| 一括編集の操作を追加 | `ClipOperationBase` を継承 | `Editing/Operations/*.cs` |
| タブを追加 | `IEditorTab` | `UI/Tabs/*.cs` |
| テンプレートのクリップ変換規則を変える | `TemplateClipTranslator` | `Templates/TemplateClipTranslator.cs` |
| UI 文言の変更・多言語化 | `UI/L.cs` | |

アバター独自のシェイプ名（例: `eye_blink_L`, `mouth_left`）は、規格の候補名に追記するか、
アバター専用の規格クラスを 1 つ作ると自動マッチングで拾えるようになります。

### 例: 一括編集の操作を追加

```csharp
using System;
using UnityEditor;
using UnityEngine;
using Syebun.FaceTrackingAnimationEditor.Editing;

[Serializable]
public sealed class InvertWeightOperation : ClipOperationBase
{
    public override string DisplayName => "ウェイト/反転 (100 - 値)";

    protected override void OnSettingsGUI() { }

    protected override bool ApplyToBinding(AnimationClip clip, EditorCurveBinding binding, ClipOperationLog log)
    {
        var curve = AnimationUtility.GetEditorCurve(clip, binding);
        var keys = curve.keys;
        for (var i = 0; i < keys.Length; i++) keys[i].value = 100f - keys[i].value;
        curve.keys = keys;
        AnimationUtility.SetEditorCurve(clip, binding, curve);
        return true;
    }
}
```

### 例: スクリプトから生成だけ呼ぶ

```csharp
var report = FaceTrackingClipGenerationService.Generate(profile);
Debug.Log(report.ToDetailString());
```

## 今後の拡張候補（未実装）

- 一括編集の操作リストの保存（`[SerializeReference]` で ScriptableObject 化）
- マッピングのコピー＆ペースト、別アバターのプロファイルからのインポート
- 左右ミラー（Left ⇔ Right の自動割り当て）
- Unified Blendshapes の合成シェイプ（EyeClosed, MouthSmile などの Blended Shapes）への対応
