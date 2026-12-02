using System.Collections.Generic;

namespace Syebun.FaceTrackingAnimationEditor.Generation
{
    /// <summary>
    /// マッピングからクリップの設計図を作る生成器。
    /// 別の作り方（例: 表情ごとに複数フレーム、MA 用のクリップ構成など）が必要になったら
    /// 実装クラスを追加すると「生成」タブで選べるようになる。
    /// </summary>
    public interface IClipGenerator
    {
        string DisplayName { get; }

        /// <summary>並び順（小さいほど上・既定として選ばれる）。</summary>
        int Order { get; }

        IEnumerable<ClipBlueprint> CreateBlueprints(ParameterMapping mapping, ClipGenerationContext context);
    }
}
