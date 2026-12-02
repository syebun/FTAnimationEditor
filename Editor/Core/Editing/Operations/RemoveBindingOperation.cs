using System;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Editing.Operations
{
    /// <summary>一致するブレンドシェイプのカーブを削除する。</summary>
    [Serializable]
    public sealed class RemoveBindingOperation : ClipOperationBase
    {
        public override string DisplayName => "バインディング/削除";
        public override int Order => 20;

        protected override void OnSettingsGUI()
        {
            if (filter.IsEmpty)
            {
                EditorGUILayout.HelpBox("対象が空欄のため実行できません（全削除防止）", MessageType.Warning);
            }
        }

        public override string Validate()
        {
            return filter.IsEmpty ? "対象（レンダラーパス / シェイプ名）を指定してください" : null;
        }

        protected override bool ApplyToBinding(AnimationClip clip, EditorCurveBinding binding, ClipOperationLog log)
        {
            AnimationUtility.SetEditorCurve(clip, binding, null);
            log.Add(clip, $"削除: {binding.path}/{binding.propertyName}");
            return true;
        }
    }
}
