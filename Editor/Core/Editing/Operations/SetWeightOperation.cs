using System;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Editing.Operations
{
    /// <summary>
    /// 一致するシェイプの全キーを指定値にする。
    /// 「0 以外のキーだけ」を選ぶと、ニュートラル（0）のキーを残したまま最大値だけ揃えられる。
    /// </summary>
    [Serializable]
    public sealed class SetWeightOperation : ClipOperationBase
    {
        public float value = 100f;
        public bool onlyNonZeroKeys = true;

        public override string DisplayName => "ウェイト/値を設定";
        public override int Order => 1;

        protected override void OnSettingsGUI()
        {
            value = EditorGUILayout.Slider("値", value, 0f, 100f);
            onlyNonZeroKeys = EditorGUILayout.Toggle(new GUIContent("0 以外のキーだけ", "0 のキー（ニュートラル）は変更しない"), onlyNonZeroKeys);
        }

        protected override bool ApplyToBinding(AnimationClip clip, EditorCurveBinding binding, ClipOperationLog log)
        {
            var curve = AnimationUtility.GetEditorCurve(clip, binding);
            if (curve == null) return false;

            var keys = curve.keys;
            var changed = false;
            for (var i = 0; i < keys.Length; i++)
            {
                if (onlyNonZeroKeys && Mathf.Approximately(keys[i].value, 0f)) continue;
                if (Mathf.Approximately(keys[i].value, value)) continue;
                keys[i].value = value;
                changed = true;
            }

            if (!changed) return false;
            curve.keys = keys;
            AnimationUtility.SetEditorCurve(clip, binding, curve);
            return true;
        }
    }
}
