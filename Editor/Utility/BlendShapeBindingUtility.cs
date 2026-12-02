using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Utility
{
    /// <summary>
    /// SkinnedMeshRenderer のブレンドシェイプ用 EditorCurveBinding の作成・判定。
    /// </summary>
    public static class BlendShapeBindingUtility
    {
        public const string PropertyPrefix = "blendShape.";

        public static EditorCurveBinding Create(string rendererPath, string blendShapeName)
        {
            return EditorCurveBinding.FloatCurve(rendererPath ?? "", typeof(SkinnedMeshRenderer), PropertyPrefix + blendShapeName);
        }

        public static bool IsBlendShape(EditorCurveBinding binding)
        {
            return binding.type == typeof(SkinnedMeshRenderer)
                   && binding.propertyName != null
                   && binding.propertyName.StartsWith(PropertyPrefix);
        }

        public static string GetBlendShapeName(EditorCurveBinding binding)
        {
            return IsBlendShape(binding) ? binding.propertyName.Substring(PropertyPrefix.Length) : null;
        }

        /// <summary>binding のカーブを newBinding に付け替える。</summary>
        public static void MoveCurve(AnimationClip clip, EditorCurveBinding from, EditorCurveBinding to)
        {
            var curve = AnimationUtility.GetEditorCurve(clip, from);
            AnimationUtility.SetEditorCurve(clip, from, null);
            AnimationUtility.SetEditorCurve(clip, to, curve);
        }
    }
}
