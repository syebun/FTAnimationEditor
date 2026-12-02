using System;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Editing.Operations
{
    /// <summary>全クリップに指定シェイプの固定値キーを追加する（既にあれば上書き可）。</summary>
    [Serializable]
    public sealed class AddBlendShapeKeyOperation : ClipOperationBase
    {
        public string rendererPath = "Body";
        public string blendShapeName = "";
        public float value = 0f;
        public bool overwriteExisting = false;

        public override string DisplayName => "バインディング/シェイプを追加";
        public override int Order => 12;

        protected override bool UseFilter => false;

        protected override void OnSettingsGUI()
        {
            rendererPath = EditorGUILayout.TextField("レンダラーパス", rendererPath);
            blendShapeName = EditorGUILayout.TextField("シェイプ名", blendShapeName);
            value = EditorGUILayout.Slider("値", value, 0f, 100f);
            overwriteExisting = EditorGUILayout.Toggle("既存なら上書き", overwriteExisting);
        }

        public override string Validate()
        {
            return string.IsNullOrEmpty(blendShapeName) ? "シェイプ名が空です" : null;
        }

        public override bool Apply(AnimationClip clip, ClipOperationLog log)
        {
            var binding = BlendShapeBindingUtility.Create(rendererPath, blendShapeName);
            var exists = AnimationUtility.GetEditorCurve(clip, binding) != null;
            if (exists && !overwriteExisting) return false;

            // クリップ長に合わせる（最低 1 フレーム）
            var frameRate = clip.frameRate > 0f ? clip.frameRate : 60f;
            var end = Mathf.Max(clip.length, 1f / frameRate);
            AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, end, value));
            log.Add(clip, $"{(exists ? "上書き" : "追加")}: {rendererPath}/{blendShapeName} = {value}");
            return true;
        }

        protected override bool ApplyToBinding(AnimationClip clip, EditorCurveBinding binding, ClipOperationLog log) => false;
    }
}
