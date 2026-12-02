using System.Collections.Generic;

namespace Syebun.FaceTrackingAnimationEditor.Generation
{
    /// <summary>
    /// 標準の生成器。パラメータ 1 つにつき
    ///   Unidirectional: 正側 (+ ニュートラル)
    ///   Bidirectional : 正側 / 負側 (+ ニュートラル)
    /// のブレンドシェイプ固定値クリップを作る（BlendTree の 1D 用）。
    /// </summary>
    public sealed class BlendShapeClipGenerator : IClipGenerator
    {
        public string DisplayName => "ブレンドシェイプ (正/負/ニュートラル)";
        public int Order => 0;

        public IEnumerable<ClipBlueprint> CreateBlueprints(ParameterMapping mapping, ClipGenerationContext context)
        {
            var settings = context.Settings;
            var bidirectional = mapping.IsBidirectional;

            // 正側
            var positive = context.CreateBlueprint(mapping, ClipKind.Positive);
            if (bidirectional && settings.includeCounterpartZeroKeys)
            {
                AddTargets(positive, mapping.negativeTargets, zero: true);
            }
            AddTargets(positive, mapping.positiveTargets, zero: false);
            yield return positive;

            // 負側
            if (bidirectional)
            {
                var negative = context.CreateBlueprint(mapping, ClipKind.Negative);
                if (settings.includeCounterpartZeroKeys)
                {
                    AddTargets(negative, mapping.positiveTargets, zero: true);
                }
                AddTargets(negative, mapping.negativeTargets, zero: false);
                yield return negative;
            }

            // ニュートラル
            if (settings.generateNeutralClip)
            {
                var neutral = context.CreateBlueprint(mapping, ClipKind.Neutral);
                foreach (var target in mapping.EnumerateAllTargets())
                {
                    neutral.SetKey(target.rendererPath, target.blendShapeName, 0f);
                }
                yield return neutral;
            }
        }

        private static void AddTargets(ClipBlueprint blueprint, List<BlendShapeTarget> targets, bool zero)
        {
            foreach (var t in targets)
            {
                if (t == null || !t.IsValid) continue;
                // zero キーは「本来の値」を上書きしない
                blueprint.SetKey(t.rendererPath, t.blendShapeName, zero ? 0f : t.weight, overwrite: !zero);
            }
        }
    }
}
