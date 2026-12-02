using System.Collections.Generic;

namespace Syebun.FaceTrackingAnimationEditor.Standards
{
    /// <summary>
    /// 規格実装の共通基底。<see cref="Build"/> でパラメータを列挙するだけでよい。
    /// </summary>
    public abstract class FaceTrackingStandardBase : IFaceTrackingStandard
    {
        private List<FaceTrackingParameterDefinition> _parameters;

        public abstract string Id { get; }
        public abstract string DisplayName { get; }
        public virtual int Order => 100;

        public IReadOnlyList<FaceTrackingParameterDefinition> Parameters
        {
            get
            {
                if (_parameters == null)
                {
                    _parameters = new List<FaceTrackingParameterDefinition>();
                    Build(_parameters);
                }
                return _parameters;
            }
        }

        /// <summary>パラメータ定義を list に追加する。</summary>
        protected abstract void Build(List<FaceTrackingParameterDefinition> list);

        // ---- 定義作成用ヘルパー ----------------------------------------------------

        protected static FaceTrackingParameterDefinition Uni(string name, string group, params string[] candidates)
        {
            return FaceTrackingParameterDefinition.Uni(name, group, Prepend(name, candidates));
        }

        protected static FaceTrackingParameterDefinition Bi(string name, string group, string[] positive, string[] negative)
        {
            return FaceTrackingParameterDefinition.Bi(name, group, positive, negative);
        }

        /// <summary>
        /// "{baseName}Left" / "{baseName}Right" の 2 つを追加する。
        /// extraBaseNames には別名（例: ARKit 名 "eyeSquint"）を渡すと候補に "{extra}Left" 等が加わる。
        /// </summary>
        protected static void AddLeftRight(List<FaceTrackingParameterDefinition> list, string baseName, string group, params string[] extraBaseNames)
        {
            foreach (var side in new[] { "Left", "Right" })
            {
                var candidates = new List<string>();
                foreach (var extra in extraBaseNames)
                {
                    candidates.Add(extra + side);
                    candidates.Add(extra + "_" + side[0]); // 例: eyeSquint_L
                }
                candidates.Add(baseName + "_" + side[0]);
                list.Add(Uni(baseName + side, group, candidates.ToArray()));
            }
        }

        private static string[] Prepend(string first, string[] rest)
        {
            var result = new string[(rest?.Length ?? 0) + 1];
            result[0] = first;
            rest?.CopyTo(result, 1);
            return result;
        }
    }
}
