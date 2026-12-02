using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Utility
{
    public static class AnimationPathUtility
    {
        /// <summary>root から target への Animation 用相対パス（root 自身なら空文字）。</summary>
        public static string GetRelativePath(Transform root, Transform target)
        {
            if (root == null || target == null || root == target) return "";
            return AnimationUtility.CalculateTransformPath(target, root);
        }

        /// <summary>root 以下から相対パスで Transform を探す。</summary>
        public static Transform Find(Transform root, string relativePath)
        {
            if (root == null) return null;
            if (string.IsNullOrEmpty(relativePath)) return root;
            return root.Find(relativePath);
        }
    }
}
