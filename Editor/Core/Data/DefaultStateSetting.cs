using System;
using System.Collections.Generic;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor
{
    /// <summary>
    /// デフォルト状態（ニュートラル）の設定 1 枠。テンプレートのニュートラルクリップ（Eye_Closed_Neutral_Left など）ごとに持つ。
    /// ニュートラルクリップにはこの値を、同じ BlendTree でそれを共有するクリップ（Eye_Closed_Left など）には 0 を書く。
    /// </summary>
    [Serializable]
    public class DefaultStateSetting
    {
        [Tooltip("無効にすると生成に反映しない")]
        public bool enabled = true;

        [Tooltip("テンプレートのニュートラルクリップ名（全シェイプが 0 で、BlendTree で他のクリップと並んでいるもの）")]
        public string neutralClipName = "";

        [Tooltip("デフォルト状態のブレンドシェイプと値")]
        public List<BlendShapeTarget> targets = new List<BlendShapeTarget>();

        /// <summary>有効な（名前が入っている）ターゲットを列挙する。</summary>
        public IEnumerable<BlendShapeTarget> EnumerateTargets()
        {
            if (targets == null) yield break;
            foreach (var t in targets)
            {
                if (t != null && t.IsValid) yield return t;
            }
        }
    }
}
