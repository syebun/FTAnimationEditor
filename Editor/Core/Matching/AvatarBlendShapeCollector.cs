using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Matching
{
    /// <summary>アバター内の 1 つの SkinnedMeshRenderer とそのブレンドシェイプ名一覧。</summary>
    public sealed class RendererBlendShapes
    {
        public string Path { get; }
        public SkinnedMeshRenderer Renderer { get; }
        public string[] BlendShapeNames { get; }

        private readonly HashSet<string> _nameSet;

        public RendererBlendShapes(string path, SkinnedMeshRenderer renderer, string[] blendShapeNames)
        {
            Path = path;
            Renderer = renderer;
            BlendShapeNames = blendShapeNames;
            _nameSet = new HashSet<string>(blendShapeNames);
        }

        public bool Contains(string blendShapeName) => _nameSet.Contains(blendShapeName);
    }

    public static class AvatarBlendShapeCollector
    {
        /// <summary>自動マッチングで優先するレンダラー名（部分一致・小文字）。</summary>
        private static readonly string[] PreferredRendererKeywords = { "body", "face", "head" };

        public static List<RendererBlendShapes> Collect(Transform root)
        {
            var result = new List<RendererBlendShapes>();
            if (root == null) return result;

            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = smr.sharedMesh;
                if (mesh == null || mesh.blendShapeCount == 0) continue;

                var names = new string[mesh.blendShapeCount];
                for (var i = 0; i < names.Length; i++)
                {
                    names[i] = mesh.GetBlendShapeName(i);
                }

                result.Add(new RendererBlendShapes(AnimationPathUtility.GetRelativePath(root, smr.transform), smr, names));
            }

            // 顔メッシュっぽいもの → ブレンドシェイプが多いもの の順（OrderBy は安定ソート）
            return result
                .OrderBy(r => IsPreferred(r) ? 0 : 1)
                .ThenByDescending(r => r.BlendShapeNames.Length)
                .ToList();
        }

        private static bool IsPreferred(RendererBlendShapes r)
        {
            var name = r.Renderer.name.ToLowerInvariant();
            return PreferredRendererKeywords.Any(k => name.Contains(k));
        }
    }
}
