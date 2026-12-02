using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Generation
{
    public enum ClipWriteResult
    {
        Created,
        Updated,
        Skipped,
    }

    /// <summary>
    /// <see cref="ClipBlueprint"/> を .anim アセットとして書き出す。
    /// 既存アセットは中身だけ差し替えるため GUID（BlendTree などからの参照）は維持される。
    /// </summary>
    public static class ClipAssetWriter
    {
        public static ClipWriteResult Write(ClipBlueprint blueprint, ClipGenerationSettings settings, out AnimationClip clip)
        {
            var path = blueprint.AssetPath;
            clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            var isNew = clip == null;

            if (!isNew && !settings.overwriteExisting) return ClipWriteResult.Skipped;

            if (isNew)
            {
                clip = new AnimationClip { name = blueprint.Name };
            }
            else
            {
                Undo.RecordObject(clip, "Update Face Tracking Clip");
                clip.ClearCurves();
            }

            var frameRate = settings.frameRate > 0f ? settings.frameRate : 60f;
            clip.frameRate = frameRate;
            var endTime = 1f / frameRate;

            foreach (var key in blueprint.Keys)
            {
                var binding = BlendShapeBindingUtility.Create(key.rendererPath, key.blendShapeName);
                var curve = AnimationCurve.Constant(0f, endTime, key.weight);
                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }

            if (isNew)
            {
                AssetDatabase.CreateAsset(clip, path);
                return ClipWriteResult.Created;
            }

            EditorUtility.SetDirty(clip);
            return ClipWriteResult.Updated;
        }
    }
}
