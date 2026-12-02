using System.Collections.Generic;

namespace Syebun.FaceTrackingAnimationEditor.Standards
{
    /// <summary>
    /// フェイストラッキングの規格（パラメータ一覧）。
    /// このインターフェースを実装した public なクラス（引数なしコンストラクタ必須）を追加するだけで、
    /// ウィンドウの「規格」プルダウンに自動で表示される。
    /// </summary>
    public interface IFaceTrackingStandard
    {
        /// <summary>プロファイルに保存される一意な ID。変更しないこと。</summary>
        string Id { get; }

        /// <summary>UI 表示名。</summary>
        string DisplayName { get; }

        /// <summary>プルダウンの並び順（小さいほど上）。</summary>
        int Order { get; }

        IReadOnlyList<FaceTrackingParameterDefinition> Parameters { get; }
    }
}
