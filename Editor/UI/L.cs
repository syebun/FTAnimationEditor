namespace Syebun.FaceTrackingAnimationEditor.UI
{
    /// <summary>
    /// UI 文字列の置き場所。多言語化する場合はここを差し替える。
    /// </summary>
    internal static class L
    {
        public const string WindowTitle = "FT Animation Editor";
        public const string MenuPath = "Tools/syebun/Face Tracking Animation Editor";

        // 共通
        public const string Profile = "プロファイル";
        public const string NewProfile = "新規作成";
        public const string AvatarRoot = "アバタールート";
        public const string NeedProfile = "プロファイルを指定するか「新規作成」してください。";
        public const string NeedAvatar = "アバタールートを指定するとブレンドシェイプを選択できます。";
        public const string None = "(未設定)";
        public const string MissingMark = "⚠ 見つかりません";

        // マッピング
        public const string TabMapping = "マッピング";
        public const string Standard = "規格";
        public const string InitFromStandard = "規格から初期化";
        public const string AutoMatch = "自動マッチング";
        public const string OverwriteAssigned = "割当済みも上書き";
        public const string Search = "検索";
        public const string OnlyUnassigned = "未割当のみ";
        public const string ExpandAll = "全て開く";
        public const string CollapseAll = "全て閉じる";
        public const string PositiveTargets = "正側 (+1)";
        public const string NegativeTargets = "負側 (-1)";
        public const string Targets = "ターゲット";

        // デフォルト状態
        public const string TabDefaultState = "デフォルト状態";
        public const string DefaultStateHelp = "テンプレートのニュートラルクリップ（Eye_Closed_Neutral_Left など）ごとに、デフォルト状態のシェイプキーと値を設定します。\nテンプレート生成時、ニュートラルクリップにはこの値が入り、同じ BlendTree でそれを共有するクリップ（Eye_Closed_Left など）には 0 が入ります（そのクリップ自身が動かすシェイプはそちらを優先）。";
        public const string DefaultStateNeedTemplate = "テンプレート生成タブでテンプレート Prefab を選択してください。";
        public const string DefaultStateNeutralClip = "ニュートラルクリップ";
        public const string DefaultStateNoCandidate = "（追加できる枠はありません）";
        public const string DefaultStateAdd = "追加";
        public const string DefaultStateAddAll = "すべて追加";
        public const string DefaultStateEmpty = "枠がありません。上のプルダウンからニュートラルクリップを選んで追加してください。";
        public const string DefaultStateNotInTemplate = "⚠ テンプレートに無い";
        public const string DefaultStateSharing = "共有するクリップ: ";
        public const string DefaultStateTargets = "デフォルト状態のシェイプ";
        public const string DefaultStateTargetsTooltip = "ニュートラルクリップでの値。共有するクリップでは 0 になる";
        public const string AddTarget = "+ シェイプ追加";
        public const string PickShapeTooltip = "クリックしてシェイプキーを選択";
        public const string PickShapeTitle = "シェイプキーを選択";
        public const string PickShapeMesh = "メッシュ";
        public const string PickShapeHint = "チェックまたは Ctrl+クリックで複数選択、Shift+クリックで範囲選択";
        public const string PickShapeEmpty = "一致するシェイプキーがありません";
        public const string PickShapeStale = "選択中に元の行が変更されたため、反映しませんでした。もう一度選択してください。";
        public const string PickShapeOk = "決定";
        public const string PickShapeCancel = "キャンセル";
        public const string AddCurrentShapes = "+ 現在値から追加";
        public const string AddCurrentShapesTooltip = "自動マッチングの対象メッシュで、現在 0 以外の値になっているシェイプキーをその値のウェイトで追加する（既にあるものはウェイトを更新）";
        public const string AddParameter = "+ パラメータ追加";
        public const string RemoveUnusedParameters = "未割当パラメータを削除";
        public const string MatchingRenderers = "自動マッチングの対象メッシュ";
        public const string SelectAll = "全選択";
        public const string DeselectAll = "全解除";

        // テンプレート生成
        public const string TabTemplate = "テンプレート生成";
        public const string TemplateSource = "テンプレート";
        public const string TemplateRoot = "基準フォルダ（自動）";
        public const string TemplateRootTooltip = "Prefab と置き換え対象のクリップ・コントローラーに共通するフォルダ。出力はここからの相対構成を保つ";
        public const string TemplatePrefab = "テンプレート Prefab";
        public const string NotPrefabAsset = "プロジェクト内の Prefab アセットを選択してください（シーン上のオブジェクトやモデルは不可）。";
        public const string OutputPrefabName = "出力 Prefab 名";
        public const string UnassignedPolicy = "未割当シェイプ";
        public const string DefaultFaceClip = "表情リセット用クリップ";
        public const string CopyAllAnimationAssets = "関連する Animation / Animator をすべてコピーする";
        public const string TemplateAnalysis = "解析";
        public const string AddTemplateShapes = "テンプレートのシェイプをマッピングに追加";
        public const string Reanalyze = "再解析";
        public const string GenerateFromTemplate = "テンプレートから生成";
        public const string AvatarNamePlaceholder = "<アバタールート名>";
        public const string NeedAvatarForOutput = "アバタールートを指定してください。出力先の中にアバタールート名のフォルダを作って出力します。";
        public const string GenerateDefaultFaceOnly = "表情リセット用クリップのみ生成";
        public const string GenerateDefaultFaceOnlyTooltip = "表情リセット用クリップだけを、対象メッシュの現在のシェイプキーの値で作り直す。出力先は通常の生成と同じで、生成済みの Prefab はそのまま新しい値を使う。テンプレートに無い場合は <出力先>/Animations/<名前>.anim に新規作成（要アバター指定）";
        public const string SelectPrefab = "生成した Prefab を選択";

        // 生成
        public const string TabGenerate = "クリップ生成";
        public const string OutputFolder = "出力先";
        public const string Browse = "参照";
        public const string Generator = "生成方式";
        public const string Naming = "命名規則";
        public const string Options = "オプション";
        public const string Preview = "プレビュー更新";
        public const string Generate = "一括生成";
        public const string SendToBatchEdit = "生成したクリップを一括編集へ送る";

        // 一括編集
        public const string TabBatchEdit = "一括編集";
        public const string TargetClips = "対象クリップ";
        public const string AddFromSelection = "選択中から追加";
        public const string Clear = "クリア";
        public const string DropHere = "ここに AnimationClip / フォルダをドロップ";
        public const string Operations = "操作";
        public const string AddOperation = "+ 操作を追加";
        public const string ApplyOperations = "一括適用";
    }
}
