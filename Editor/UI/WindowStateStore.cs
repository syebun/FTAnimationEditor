using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Syebun.FaceTrackingAnimationEditor.UI
{
    /// <summary>
    /// ウィンドウを閉じても、最後に選んでいたプロファイルとアバタールートを覚えておく。
    /// 保存先は EditorUserSettings（プロジェクトごと・ユーザーごと。UserSettings/ フォルダでバージョン管理外）。
    /// </summary>
    internal static class WindowStateStore
    {
        private const string Prefix = "Syebun.FaceTrackingAnimationEditor.";
        private const string ProfileKey = Prefix + "Profile";
        private const string AvatarIdKey = Prefix + "AvatarRoot.GlobalObjectId";
        private const string AvatarPathKey = Prefix + "AvatarRoot.ScenePath";

        // ---- プロファイル（アセット GUID で保存。移動・リネームしても追従する） ---------------------

        public static void SaveProfile(FaceTrackingProfile profile)
        {
            var guid = profile != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(profile)) : "";
            EditorUserSettings.SetConfigValue(ProfileKey, guid);
        }

        public static FaceTrackingProfile LoadProfile()
        {
            var guid = EditorUserSettings.GetConfigValue(ProfileKey);
            if (string.IsNullOrEmpty(guid)) return null;
            var path = AssetDatabase.GUIDToAssetPath(guid);
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<FaceTrackingProfile>(path);
        }

        // ---- アバタールート（シーン上のオブジェクト） ---------------------------------------------

        /// <summary>保存済みのアバタールートがあるか（シーンが開かれていなくても true）。</summary>
        public static bool HasSavedAvatar => !string.IsNullOrEmpty(EditorUserSettings.GetConfigValue(AvatarIdKey))
                                             || !string.IsNullOrEmpty(EditorUserSettings.GetConfigValue(AvatarPathKey));

        public static void SaveAvatar(GameObject avatar)
        {
            if (avatar == null)
            {
                EditorUserSettings.SetConfigValue(AvatarIdKey, "");
                EditorUserSettings.SetConfigValue(AvatarPathKey, "");
                return;
            }

            EditorUserSettings.SetConfigValue(AvatarIdKey, GlobalObjectId.GetGlobalObjectIdSlow(avatar).ToString());
            // GlobalObjectId で見つからないとき（オブジェクトを作り直した場合など）の予備: "シーンパス|階層パス"
            EditorUserSettings.SetConfigValue(AvatarPathKey, avatar.scene.path + "|" + GetHierarchyPath(avatar.transform));
        }

        /// <summary>保存済みのアバタールートを開いているシーンから探す。見つからなければ null。</summary>
        public static GameObject LoadAvatar()
        {
            var id = EditorUserSettings.GetConfigValue(AvatarIdKey);
            if (!string.IsNullOrEmpty(id) && GlobalObjectId.TryParse(id, out var globalId))
            {
                if (GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalId) is GameObject found) return found;
            }

            var saved = EditorUserSettings.GetConfigValue(AvatarPathKey);
            if (string.IsNullOrEmpty(saved)) return null;
            var separator = saved.IndexOf('|');
            if (separator < 0) return null;
            return FindInLoadedScene(saved.Substring(0, separator), saved.Substring(separator + 1));
        }

        private static GameObject FindInLoadedScene(string scenePath, string hierarchyPath)
        {
            if (string.IsNullOrEmpty(hierarchyPath)) return null;
            var parts = hierarchyPath.Split('/');

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || scene.path != scenePath) continue;

                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root.name != parts[0]) continue;
                    var t = parts.Length == 1 ? root.transform : root.transform.Find(string.Join("/", parts, 1, parts.Length - 1));
                    if (t != null) return t.gameObject;
                }
            }
            return null;
        }

        private static string GetHierarchyPath(Transform t)
        {
            var names = new List<string>();
            for (var current = t; current != null; current = current.parent) names.Add(current.name);
            names.Reverse();
            return string.Join("/", names);
        }
    }
}
