namespace Syebun.FaceTrackingAnimationEditor.UI
{
    /// <summary>
    /// ウィンドウのタブ 1 つ分。実装クラス（引数なしコンストラクタ）を追加すると自動でタブが増える。
    /// </summary>
    public interface IEditorTab
    {
        string Title { get; }

        /// <summary>タブの並び順（小さいほど左）。</summary>
        int Order { get; }

        void OnEnable(FaceTrackingEditorContext context);

        void OnGUI(FaceTrackingEditorContext context);
    }
}
