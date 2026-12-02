using System.Collections.Generic;
using System.Linq;
using System.Text;
using Syebun.FaceTrackingAnimationEditor.Standards;
using Syebun.FaceTrackingAnimationEditor.Utility;

namespace Syebun.FaceTrackingAnimationEditor.Matching
{
    public sealed class AutoMatchReport
    {
        public int Matched;
        public int Skipped;
        public readonly List<string> Unmatched = new List<string>();

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.Append($"一致: {Matched} / スキップ(割当済み): {Skipped} / 未検出: {Unmatched.Count}");
            if (Unmatched.Count > 0)
            {
                sb.AppendLine();
                sb.Append("未検出: ").Append(string.Join(", ", Unmatched));
            }
            return sb.ToString();
        }
    }

    /// <summary>
    /// 規格の候補名をもとに、アバターのブレンドシェイプをマッピングへ自動割り当てする。
    /// </summary>
    public sealed class BlendShapeAutoMatcher
    {
        private readonly List<IBlendShapeMatchStrategy> _strategies;

        /// <summary>プロジェクト内のすべての <see cref="IBlendShapeMatchStrategy"/> を使う。</summary>
        public BlendShapeAutoMatcher()
            : this(TypeInstanceCollector.CreateInstances<IBlendShapeMatchStrategy>())
        {
        }

        public BlendShapeAutoMatcher(IEnumerable<IBlendShapeMatchStrategy> strategies)
        {
            _strategies = strategies.OrderBy(s => s.Priority).ToList();
        }

        /// <summary>
        /// 候補を優先順に探す。優先度は「候補 → 戦略 → レンダラー → シェイプ」の順。
        /// 候補の並び順を最優先にするので、先頭の候補（規格本来の名前。UB 規格なら UB 名）が
        /// 表記ゆれ一致でも見つかれば、後ろの予備候補（ARKit 名など）の完全一致より優先される。
        /// また、後ろの候補と完全一致するシェイプはその候補のために取っておき、前の候補の表記ゆれ一致には使わない
        /// （例: UB 名 "EyeSquintLeft" が ARKit の "eyeSquintLeft" に大小無視で一致してしまうのを防ぐ）。
        /// </summary>
        public bool TryFind(IReadOnlyList<string> candidates, IReadOnlyList<RendererBlendShapes> renderers, out BlendShapeTarget target)
        {
            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                foreach (var strategy in _strategies)
                {
                    foreach (var renderer in renderers)
                    {
                        foreach (var shapeName in renderer.BlendShapeNames)
                        {
                            if (IsReservedByLaterCandidate(candidates, i, shapeName)) continue;
                            if (!strategy.IsMatch(candidate, shapeName)) continue;
                            target = new BlendShapeTarget(renderer.Path, shapeName, 100f);
                            return true;
                        }
                    }
                }
            }

            target = null;
            return false;
        }

        /// <summary>shapeName が index より後ろの候補と完全一致するか。</summary>
        private static bool IsReservedByLaterCandidate(IReadOnlyList<string> candidates, int index, string shapeName)
        {
            for (var j = index + 1; j < candidates.Count; j++)
            {
                if (string.Equals(candidates[j], shapeName, System.StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <param name="overwrite">true なら割り当て済みのマッピングも上書きする。</param>
        public AutoMatchReport Apply(
            FaceTrackingProfile profile,
            IFaceTrackingStandard standard,
            IReadOnlyList<RendererBlendShapes> renderers,
            bool overwrite)
        {
            var report = new AutoMatchReport();

            foreach (var definition in standard.Parameters)
            {
                var mapping = profile.GetOrAddMapping(definition);
                ApplySide(mapping.positiveTargets, definition.PositiveCandidates, definition.Name, renderers, overwrite, report);

                if (definition.RangeType == ParameterRangeType.Bidirectional)
                {
                    ApplySide(mapping.negativeTargets, definition.NegativeCandidates, definition.Name + "(-)", renderers, overwrite, report);
                }
            }

            return report;
        }

        private void ApplySide(
            List<BlendShapeTarget> targets,
            IReadOnlyList<string> candidates,
            string label,
            IReadOnlyList<RendererBlendShapes> renderers,
            bool overwrite,
            AutoMatchReport report)
        {
            if (!overwrite && targets.Any(t => t != null && t.IsValid))
            {
                report.Skipped++;
                return;
            }

            if (TryFind(candidates, renderers, out var found))
            {
                targets.Clear();
                targets.Add(found);
                report.Matched++;
            }
            else
            {
                report.Unmatched.Add(label);
            }
        }
    }
}
