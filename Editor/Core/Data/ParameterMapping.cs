using System;
using System.Collections.Generic;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor
{
    /// <summary>
    /// 1 つのフェイストラッキングパラメータと、アバターのブレンドシェイプとの対応。
    /// プロファイルに保存される編集対象のデータ。
    /// </summary>
    [Serializable]
    public class ParameterMapping
    {
        [Tooltip("無効にすると生成対象から外れる")]
        public bool enabled = true;

        public string parameterName = "";

        public string group = "";

        public ParameterRangeType rangeType = ParameterRangeType.Unidirectional;

        [Tooltip("正側（値 = 1）で動かすブレンドシェイプ")]
        public List<BlendShapeTarget> positiveTargets = new List<BlendShapeTarget>();

        [Tooltip("負側（値 = -1）で動かすブレンドシェイプ（Bidirectional のみ）")]
        public List<BlendShapeTarget> negativeTargets = new List<BlendShapeTarget>();

        public bool IsBidirectional => rangeType == ParameterRangeType.Bidirectional;

        public bool HasAnyTarget
        {
            get
            {
                foreach (var _ in EnumerateAllTargets()) return true;
                return false;
            }
        }

        public List<BlendShapeTarget> GetTargets(ClipKind kind)
        {
            return kind == ClipKind.Negative ? negativeTargets : positiveTargets;
        }

        /// <summary>有効な（名前が入っている）ターゲットをすべて列挙する。</summary>
        public IEnumerable<BlendShapeTarget> EnumerateAllTargets()
        {
            foreach (var t in positiveTargets)
            {
                if (t != null && t.IsValid) yield return t;
            }

            if (!IsBidirectional) yield break;

            foreach (var t in negativeTargets)
            {
                if (t != null && t.IsValid) yield return t;
            }
        }

        public static ParameterMapping FromDefinition(FaceTrackingParameterDefinition definition)
        {
            return new ParameterMapping
            {
                parameterName = definition.Name,
                group = definition.Group,
                rangeType = definition.RangeType,
            };
        }
    }
}
