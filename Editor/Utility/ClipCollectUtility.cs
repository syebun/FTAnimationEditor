using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Utility
{
    /// <summary>
    /// 選択やドラッグ＆ドロップされたオブジェクトから AnimationClip を集める。
    /// フォルダが含まれていれば配下を再帰的に検索する。
    /// </summary>
    public static class ClipCollectUtility
    {
        public static List<AnimationClip> Collect(IEnumerable<Object> objects)
        {
            var result = new List<AnimationClip>();
            var seen = new HashSet<AnimationClip>();

            foreach (var obj in objects)
            {
                if (obj == null) continue;

                if (obj is AnimationClip clip)
                {
                    if (seen.Add(clip)) result.Add(clip);
                    continue;
                }

                var path = AssetDatabase.GetAssetPath(obj);
                if (string.IsNullOrEmpty(path) || !AssetDatabase.IsValidFolder(path)) continue;

                foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { path }))
                {
                    var assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    var found = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
                    if (found != null && seen.Add(found)) result.Add(found);
                }
            }

            return result;
        }

        public static List<AnimationClip> CollectFromSelection()
        {
            return Collect(Selection.objects);
        }
    }
}
