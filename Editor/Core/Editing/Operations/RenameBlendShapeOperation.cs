using System;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Editing.Operations
{
    /// <summary>
    /// ブレンドシェイプ名を置換する（別アバターへの流用・シェイプ名変更への追従用）。
    /// 対象はフィルタで絞り込み、名前中の文字列を置換する。
    /// </summary>
    [Serializable]
    public sealed class RenameBlendShapeOperation : ClipOperationBase
    {
        public string find = "";
        public string replace = "";

        public override string DisplayName => "バインディング/シェイプ名を置換";
        public override int Order => 10;

        protected override void OnSettingsGUI()
        {
            find = EditorGUILayout.TextField("検索文字列", find);
            replace = EditorGUILayout.TextField("置換後", replace);
        }

        public override string Validate()
        {
            return string.IsNullOrEmpty(find) ? "検索文字列が空です" : null;
        }

        protected override bool ApplyToBinding(AnimationClip clip, EditorCurveBinding binding, ClipOperationLog log)
        {
            var oldName = BlendShapeBindingUtility.GetBlendShapeName(binding);
            if (oldName == null || !oldName.Contains(find)) return false;

            var newName = oldName.Replace(find, replace);
            if (newName == oldName) return false;

            var newBinding = BlendShapeBindingUtility.Create(binding.path, newName);
            if (AnimationUtility.GetEditorCurve(clip, newBinding) != null)
            {
                log.Add(clip, $"[スキップ] {newName} は既に存在します");
                return false;
            }

            BlendShapeBindingUtility.MoveCurve(clip, binding, newBinding);
            log.Add(clip, $"{oldName} → {newName}");
            return true;
        }
    }
}
