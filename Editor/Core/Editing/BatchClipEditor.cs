using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Editing
{
    /// <summary>
    /// 複数クリップに複数の操作を順番に適用する窓口。Undo 対応。
    /// </summary>
    public static class BatchClipEditor
    {
        public static ClipOperationLog Apply(IEnumerable<AnimationClip> clips, IReadOnlyList<IClipOperation> operations)
        {
            var log = new ClipOperationLog();
            var targets = clips.Where(c => c != null).Distinct().ToArray();
            if (targets.Length == 0 || operations.Count == 0) return log;

            foreach (var op in operations)
            {
                var error = op.Validate();
                if (error != null)
                {
                    log.Add(null, $"[中止] {op.DisplayName}: {error}");
                    return log;
                }
            }

            Undo.RecordObjects(targets.Cast<UnityEngine.Object>().ToArray(), "Face Tracking Animation 一括編集");

            try
            {
                for (var i = 0; i < targets.Length; i++)
                {
                    var clip = targets[i];
                    EditorUtility.DisplayProgressBar("Face Tracking Animation 一括編集", clip.name, (float)i / targets.Length);

                    var changed = false;
                    foreach (var op in operations)
                    {
                        try
                        {
                            changed |= op.Apply(clip, log);
                        }
                        catch (Exception e)
                        {
                            log.Add(clip, $"[エラー] {op.DisplayName}: {e.Message}");
                            Debug.LogException(e);
                        }
                    }

                    log.ProcessedClipCount++;
                    if (changed)
                    {
                        log.ChangedClipCount++;
                        EditorUtility.SetDirty(clip);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.SaveAssets();
            }

            return log;
        }
    }
}
