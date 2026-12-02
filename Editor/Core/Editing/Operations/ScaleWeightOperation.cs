using System;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Editing.Operations
{
    /// <summary>ウェイトを「値 × 倍率 + オフセット」に変換する。</summary>
    [Serializable]
    public sealed class ScaleWeightOperation : ClipOperationBase
    {
        public float multiplier = 1f;
        public float offset = 0f;
        public bool clamp = true;

        public override string DisplayName => "ウェイト/倍率・オフセット";
        public override int Order => 0;

        protected override void OnSettingsGUI()
        {
            multiplier = EditorGUILayout.FloatField("倍率", multiplier);
            offset = EditorGUILayout.FloatField("オフセット", offset);
            clamp = EditorGUILayout.Toggle("0〜100 に制限", clamp);
        }

        protected override bool ApplyToBinding(AnimationClip clip, EditorCurveBinding binding, ClipOperationLog log)
        {
            var curve = AnimationUtility.GetEditorCurve(clip, binding);
            if (curve == null) return false;

            var keys = curve.keys;
            var changed = false;
            for (var i = 0; i < keys.Length; i++)
            {
                var v = keys[i].value * multiplier + offset;
                if (clamp) v = Mathf.Clamp(v, 0f, 100f);
                if (!Mathf.Approximately(v, keys[i].value))
                {
                    keys[i].value = v;
                    changed = true;
                }
            }

            if (!changed) return false;
            curve.keys = keys;
            AnimationUtility.SetEditorCurve(clip, binding, curve);
            return true;
        }
    }
}
