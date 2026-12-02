using System.Collections.Generic;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Templates
{
    /// <summary>
    /// デフォルト状態の設定をクリップへ書き込む。
    ///   ・ニュートラルクリップ: 設定した値で上書き
    ///   ・それを共有するクリップ: そのシェイプが無ければ 0 を追加（あればクリップ側の値を優先）
    /// </summary>
    public static class DefaultStateApplier
    {
        /// <returns>書き込んだシェイプ数</returns>
        public static int ApplyNeutral(AnimationClip clip, DefaultStateSetting setting)
        {
            var count = 0;
            foreach (var t in setting.EnumerateTargets())
            {
                AnimationUtility.SetEditorCurve(clip, BlendShapeBindingUtility.Create(t.rendererPath, t.blendShapeName), Constant(clip, t.weight));
                count++;
            }
            return count;
        }

        /// <returns>追加したシェイプ数</returns>
        public static int ApplyRelated(AnimationClip clip, DefaultStateSetting setting)
        {
            var existing = new HashSet<string>();
            foreach (var b in AnimationUtility.GetCurveBindings(clip)) existing.Add(b.path + "\n" + b.propertyName);

            var count = 0;
            foreach (var t in setting.EnumerateTargets())
            {
                var binding = BlendShapeBindingUtility.Create(t.rendererPath, t.blendShapeName);
                if (!existing.Add(binding.path + "\n" + binding.propertyName)) continue;
                AnimationUtility.SetEditorCurve(clip, binding, Constant(clip, 0f));
                count++;
            }
            return count;
        }

        /// <summary>クリップの長さに合わせた固定値カーブ（長さ 0 なら時刻 0 のキー 1 つ）。</summary>
        private static AnimationCurve Constant(AnimationClip clip, float value)
        {
            if (clip.length <= 0f) return new AnimationCurve(new Keyframe(0f, value));
            return AnimationCurve.Constant(0f, clip.length, value);
        }
    }
}
