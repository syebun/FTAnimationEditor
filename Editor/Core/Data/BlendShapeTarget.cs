using System;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor
{
    /// <summary>
    /// 「どのレンダラーの、どのブレンドシェイプを、いくつにするか」を表す最小単位。
    /// </summary>
    [Serializable]
    public class BlendShapeTarget
    {
        [Tooltip("アバタールートからの SkinnedMeshRenderer の相対パス")]
        public string rendererPath = "";

        [Tooltip("ブレンドシェイプ名")]
        public string blendShapeName = "";

        [Tooltip("パラメータ最大時のウェイト (0-100)")]
        [Range(0f, 100f)]
        public float weight = 100f;

        public BlendShapeTarget()
        {
        }

        public BlendShapeTarget(string rendererPath, string blendShapeName, float weight = 100f)
        {
            this.rendererPath = rendererPath ?? "";
            this.blendShapeName = blendShapeName ?? "";
            this.weight = weight;
        }

        /// <summary>同一ターゲット判定用のキー。</summary>
        public string Key => rendererPath + "::" + blendShapeName;

        public bool IsValid => !string.IsNullOrEmpty(blendShapeName);

        public BlendShapeTarget Clone() => new BlendShapeTarget(rendererPath, blendShapeName, weight);

        public override string ToString() => $"{rendererPath}/{blendShapeName} = {weight}";
    }
}
