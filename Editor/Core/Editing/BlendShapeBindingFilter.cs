using System;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Editing
{
    /// <summary>
    /// 操作の対象にするブレンドシェイプバインディングの絞り込み条件（空欄 = すべて）。
    /// </summary>
    [Serializable]
    public class BlendShapeBindingFilter
    {
        public enum MatchMode
        {
            Contains,
            Exact,
            StartsWith,
            EndsWith,
        }

        public string rendererPath = "";
        public string blendShapeName = "";
        public MatchMode mode = MatchMode.Contains;
        public bool ignoreCase = true;

        public bool IsEmpty => string.IsNullOrEmpty(rendererPath) && string.IsNullOrEmpty(blendShapeName);

        public bool IsMatch(EditorCurveBinding binding)
        {
            if (!BlendShapeBindingUtility.IsBlendShape(binding)) return false;
            return Match(binding.path, rendererPath, MatchMode.Exact)
                   && Match(BlendShapeBindingUtility.GetBlendShapeName(binding), blendShapeName, mode);
        }

        private bool Match(string value, string pattern, MatchMode matchMode)
        {
            if (string.IsNullOrEmpty(pattern)) return true;
            var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            value = value ?? "";
            switch (matchMode)
            {
                case MatchMode.Exact: return string.Equals(value, pattern, comparison);
                case MatchMode.StartsWith: return value.StartsWith(pattern, comparison);
                case MatchMode.EndsWith: return value.EndsWith(pattern, comparison);
                default: return value.IndexOf(pattern, comparison) >= 0;
            }
        }

        public void OnGUI()
        {
            rendererPath = EditorGUILayout.TextField(new GUIContent("レンダラーパス", "完全一致。空欄ですべて"), rendererPath);
            blendShapeName = EditorGUILayout.TextField(new GUIContent("シェイプ名", "空欄ですべて"), blendShapeName);
            using (new EditorGUILayout.HorizontalScope())
            {
                mode = (MatchMode)EditorGUILayout.EnumPopup("一致方法", mode);
                ignoreCase = EditorGUILayout.ToggleLeft("大小無視", ignoreCase, GUILayout.Width(80));
            }
        }
    }
}
