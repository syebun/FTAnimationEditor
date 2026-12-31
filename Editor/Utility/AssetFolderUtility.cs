using System.IO;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Utility
{
    public static class AssetFolderUtility
    {
        public static string Normalize(string path)
        {
            return string.IsNullOrEmpty(path) ? "" : path.Replace('\\', '/').TrimEnd('/');
        }

        public static bool IsUnderAssets(string path)
        {
            path = Normalize(path);
            return path == "Assets" || path.StartsWith("Assets/");
        }

        /// <summary>"Assets/a/b/c" のようなフォルダを階層ごとに作成する。</summary>
        public static void EnsureFolder(string folder)
        {
            folder = Normalize(folder);
            if (!IsUnderAssets(folder))
            {
                throw new System.ArgumentException($"Assets/ 以下のパスを指定してください: {folder}");
            }

            if (AssetDatabase.IsValidFolder(folder)) return;

            var parts = folder.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        /// <summary>
        /// 出力先を選ぶダイアログの初期フォルダ（絶対パス）。
        /// folder が設定されていればその場所（まだ無ければ、存在する一番近い親フォルダ）、空なら owner アセットのある場所。
        /// </summary>
        public static string GetBrowseStartFolder(string folder, Object owner)
        {
            var current = Normalize(folder?.Trim());
            while (IsUnderAssets(current))
            {
                if (AssetDatabase.IsValidFolder(current)) return ToAbsolute(current);
                current = Normalize(Path.GetDirectoryName(current));
            }

            var ownerFolder = Normalize(Path.GetDirectoryName(AssetDatabase.GetAssetPath(owner)));
            return AssetDatabase.IsValidFolder(ownerFolder) ? ToAbsolute(ownerFolder) : Normalize(Application.dataPath);
        }

        private static string ToAbsolute(string assetFolder)
        {
            return Normalize(Path.GetFullPath(assetFolder));
        }

        /// <summary>OS の絶対パスを "Assets/..." に変換する。プロジェクト外なら null。</summary>
        public static string ToProjectRelative(string absolutePath)
        {
            if (string.IsNullOrEmpty(absolutePath)) return null;
            var full = Normalize(Path.GetFullPath(absolutePath));
            var dataPath = Normalize(Path.GetFullPath(Application.dataPath));
            if (full == dataPath) return "Assets";
            if (full.StartsWith(dataPath + "/")) return "Assets" + full.Substring(dataPath.Length);
            return null;
        }
    }
}
