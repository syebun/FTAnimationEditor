using System;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Editing.Operations
{
    /// <summary>レンダラーのパスを付け替える（メッシュ名・階層変更への追従用）。</summary>
    [Serializable]
    public sealed class ChangeRendererPathOperation : ClipOperationBase
    {
        public string fromPath = "Body";
        public string toPath = "";

        public override string DisplayName => "バインディング/レンダラーパスを変更";
        public override int Order => 11;

        // パスは専用の欄で指定するのでフィルタ UI は不要
        protected override bool UseFilter => false;

        protected override void OnSettingsGUI()
        {
            fromPath = EditorGUILayout.TextField("変更前パス", fromPath);
            toPath = EditorGUILayout.TextField("変更後パス", toPath);
        }

        public override string Validate()
        {
            return fromPath == toPath ? "変更前と変更後が同じです" : null;
        }

        protected override bool ApplyToBinding(AnimationClip clip, EditorCurveBinding binding, ClipOperationLog log)
        {
            if (binding.path != fromPath) return false;

            var newBinding = binding;
            newBinding.path = toPath;

            var curve = AnimationUtility.GetEditorCurve(clip, binding);
            AnimationUtility.SetEditorCurve(clip, binding, null);
            AnimationUtility.SetEditorCurve(clip, newBinding, curve);
            return true;
        }

        public override bool Apply(AnimationClip clip, ClipOperationLog log)
        {
            var changed = base.Apply(clip, log);
            if (changed) log.Add(clip, $"パス {fromPath} → {toPath}");
            return changed;
        }
    }
}
