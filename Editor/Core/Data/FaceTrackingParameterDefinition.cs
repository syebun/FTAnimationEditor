using System;
using System.Collections.Generic;

namespace Syebun.FaceTrackingAnimationEditor
{
    /// <summary>
    /// 規格（Unified Blendshapes / ARKit など）が提供する「パラメータの定義」。
    /// アセットには保存されない読み取り専用の情報で、マッピング初期化や自動マッチングに使う。
    /// </summary>
    public sealed class FaceTrackingParameterDefinition
    {
        /// <summary>パラメータ名（クリップ名の元にもなる）。</summary>
        public string Name { get; }

        /// <summary>グループ名（Eye / Mouth など）。出力サブフォルダや UI のまとまりに使う。</summary>
        public string Group { get; }

        public ParameterRangeType RangeType { get; }

        /// <summary>正側に割り当てるブレンドシェイプ名の候補（優先順）。</summary>
        public IReadOnlyList<string> PositiveCandidates { get; }

        /// <summary>負側に割り当てるブレンドシェイプ名の候補（優先順）。Bidirectional のみ使用。</summary>
        public IReadOnlyList<string> NegativeCandidates { get; }

        public FaceTrackingParameterDefinition(
            string name,
            string group,
            ParameterRangeType rangeType,
            IReadOnlyList<string> positiveCandidates,
            IReadOnlyList<string> negativeCandidates)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Group = group ?? "";
            RangeType = rangeType;
            PositiveCandidates = positiveCandidates ?? Array.Empty<string>();
            NegativeCandidates = negativeCandidates ?? Array.Empty<string>();
        }

        /// <summary>0〜1 のパラメータを定義する。</summary>
        public static FaceTrackingParameterDefinition Uni(string name, string group, params string[] candidates)
        {
            return new FaceTrackingParameterDefinition(name, group, ParameterRangeType.Unidirectional, candidates, null);
        }

        /// <summary>-1〜1 のパラメータを定義する。</summary>
        public static FaceTrackingParameterDefinition Bi(string name, string group, string[] positiveCandidates, string[] negativeCandidates)
        {
            return new FaceTrackingParameterDefinition(name, group, ParameterRangeType.Bidirectional, positiveCandidates, negativeCandidates);
        }
    }
}
