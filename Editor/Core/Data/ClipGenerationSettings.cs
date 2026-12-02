using System;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor
{
    /// <summary>
    /// クリップ生成時のオプション。
    /// </summary>
    [Serializable]
    public class ClipGenerationSettings
    {
        [Tooltip("全シェイプを 0 にするニュートラルクリップも生成する")]
        public bool generateNeutralClip = true;

        [Tooltip("Bidirectional の場合、正側クリップに負側シェイプ = 0 のキーも入れる（逆も同様）。BlendTree で値が残るのを防ぐ")]
        public bool includeCounterpartZeroKeys = true;

        [Tooltip("同名のクリップが既にある場合、中身を上書きする（GUID は維持）。オフならスキップ")]
        public bool overwriteExisting = true;

        [Tooltip("クリップのフレームレート")]
        public float frameRate = 60f;
    }
}
