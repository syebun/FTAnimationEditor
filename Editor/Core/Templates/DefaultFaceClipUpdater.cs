using System.Collections.Generic;
using Syebun.FaceTrackingAnimationEditor.Matching;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Templates
{
    public sealed class DefaultFaceClipUpdateResult
    {
        public int Renderers;
        public int Updated;
        public int Added;

        public override string ToString() => $"対象メッシュ {Renderers} / 更新 {Updated} / 追加 {Added}";
    }

    /// <summary>
    /// 「表情を無効化」したときに使うクリップ（テンプレートの F_Default）を、
    /// 対象メッシュの全シェイプの現在値（シーン上の SkinnedMeshRenderer のウェイト）で上書き・追加する。
    /// 対象メッシュ以外のバインディングはそのまま残す。
    /// </summary>
    public static class DefaultFaceClipUpdater
    {
        public static DefaultFaceClipUpdateResult Apply(AnimationClip clip, IReadOnlyList<RendererBlendShapes> renderers)
        {
            var result = new DefaultFaceClipUpdateResult();
            var bindings = new List<EditorCurveBinding>();
            var curves = new List<AnimationCurve>();

            foreach (var r in renderers)
            {
                if (r?.Renderer == null) continue;
                result.Renderers++;

                var seen = new HashSet<string>(); // 同名シェイプは最初のものだけ（バインディングは名前で決まるため）
                for (var i = 0; i < r.BlendShapeNames.Length; i++)
                {
                    var shape = r.BlendShapeNames[i];
                    if (!seen.Add(shape)) continue;

                    var value = r.Renderer.GetBlendShapeWeight(i);
                    var binding = BlendShapeBindingUtility.Create(r.Path, shape);
                    var curve = AnimationUtility.GetEditorCurve(clip, binding);

                    if (curve != null)
                    {
                        // 既存のキーのタイミングはそのままに値だけ現在値へ
                        var keys = curve.keys;
                        for (var k = 0; k < keys.Length; k++)
                        {
                            keys[k].value = value;
                            keys[k].inTangent = 0f;
                            keys[k].outTangent = 0f;
                        }
                        curve.keys = keys;
                        result.Updated++;
                    }
                    else
                    {
                        curve = CreateConstant(clip, value);
                        result.Added++;
                    }

                    bindings.Add(binding);
                    curves.Add(curve);
                }
            }

            if (bindings.Count > 0) AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), curves.ToArray());
            return result;
        }

        /// <summary>クリップの長さに合わせた固定値カーブ（長さ 0 のクリップなら時刻 0 のキー 1 つ）。</summary>
        private static AnimationCurve CreateConstant(AnimationClip clip, float value)
        {
            if (clip.length <= 0f) return new AnimationCurve(new Keyframe(0f, value));
            return AnimationCurve.Constant(0f, clip.length, value);
        }
    }
}
