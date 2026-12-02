using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Templates
{
    /// <summary>クリップ変換中に見つかったシェイプの分類。</summary>
    public sealed class TemplateTranslationLog
    {
        /// <summary>マッピングで置き換えたシェイプ。</summary>
        public readonly SortedSet<string> Remapped = new SortedSet<string>();

        /// <summary>マッピングが無い / 未割当で、0 以外の値を持つシェイプ（ポリシーに従って保持 or 削除）。</summary>
        public readonly SortedSet<string> Unassigned = new SortedSet<string>();

        /// <summary>マッピングが無い / 未割当で、常に 0 のシェイプ（リセット用。ポリシーに従って保持 or 削除）。</summary>
        public readonly SortedSet<string> UnassignedResetOnly = new SortedSet<string>();

        /// <summary>マッピングが無効化されているため削除したシェイプ。</summary>
        public readonly SortedSet<string> Disabled = new SortedSet<string>();
    }

    /// <summary>
    /// テンプレートのクリップを「レシピ」として読み、シェイプ名をプロファイルのマッピングで
    /// アバターの実シェイプに置き換えたクリップを作る。
    ///   ・値 = テンプレートの値 × (ターゲットのウェイト / 100)。キーのタイミングはテンプレートのまま
    ///   ・1 つのシェイプが複数ターゲットに割り当てられていれば全部に書く
    ///   ・複数のシェイプが同じターゲットに集まった場合は、最大値の大きいカーブを採用
    ///   ・ブレンドシェイプ以外のカーブ / オブジェクト参照カーブはそのままコピー
    /// </summary>
    public static class TemplateClipTranslator
    {
        private struct Entry
        {
            public EditorCurveBinding Binding;
            public AnimationCurve Curve;
            public float Peak;
        }

        public static void Translate(
            AnimationClip source,
            AnimationClip destination,
            FaceTrackingProfile profile,
            UnassignedShapePolicy policy,
            TemplateTranslationLog log)
        {
            destination.ClearCurves();
            destination.frameRate = source.frameRate;
            destination.wrapMode = source.wrapMode;
            AnimationUtility.SetAnimationClipSettings(destination, AnimationUtility.GetAnimationClipSettings(source));

            var entries = new Dictionary<string, Entry>();
            var order = new List<string>();

            foreach (var binding in AnimationUtility.GetCurveBindings(source))
            {
                var curve = AnimationUtility.GetEditorCurve(source, binding);
                if (curve == null) continue;

                var shape = BlendShapeBindingUtility.GetBlendShapeName(binding);
                if (shape == null)
                {
                    Put(entries, order, binding, curve);
                    continue;
                }

                var mapping = profile.FindMapping(shape);
                if (mapping != null && !mapping.enabled)
                {
                    log.Disabled.Add(shape);
                    continue;
                }

                var targets = mapping?.positiveTargets.Where(t => t != null && t.IsValid).ToList();
                if (targets != null && targets.Count > 0)
                {
                    foreach (var target in targets)
                    {
                        var targetBinding = BlendShapeBindingUtility.Create(target.rendererPath, target.blendShapeName);
                        Put(entries, order, targetBinding, Scale(curve, target.weight / 100f));
                    }
                    log.Remapped.Add(shape);
                }
                else
                {
                    if (curve.keys.Any(k => !Mathf.Approximately(k.value, 0f))) log.Unassigned.Add(shape);
                    else log.UnassignedResetOnly.Add(shape);
                    if (policy == UnassignedShapePolicy.KeepOriginal) Put(entries, order, binding, curve);
                }
            }

            foreach (var key in order)
            {
                var e = entries[key];
                AnimationUtility.SetEditorCurve(destination, e.Binding, e.Curve);
            }

            foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(source))
            {
                AnimationUtility.SetObjectReferenceCurve(destination, binding, AnimationUtility.GetObjectReferenceCurve(source, binding));
            }
        }

        private static void Put(Dictionary<string, Entry> entries, List<string> order, EditorCurveBinding binding, AnimationCurve curve)
        {
            var key = binding.path + "\n" + binding.type.FullName + "\n" + binding.propertyName;
            var peak = curve.keys.Length == 0 ? 0f : curve.keys.Max(k => Mathf.Abs(k.value));

            if (entries.TryGetValue(key, out var existing))
            {
                if (existing.Peak >= peak) return;
            }
            else
            {
                order.Add(key);
            }

            entries[key] = new Entry { Binding = binding, Curve = curve, Peak = peak };
        }

        private static AnimationCurve Scale(AnimationCurve curve, float factor)
        {
            if (Mathf.Approximately(factor, 1f)) return curve;
            var keys = curve.keys;
            for (var i = 0; i < keys.Length; i++)
            {
                keys[i].value *= factor;
                keys[i].inTangent *= factor;
                keys[i].outTangent *= factor;
            }
            return new AnimationCurve(keys) { preWrapMode = curve.preWrapMode, postWrapMode = curve.postWrapMode };
        }
    }
}
