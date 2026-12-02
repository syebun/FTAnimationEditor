using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor
{
    /// <summary>テンプレートのクリップにある、マッピングが未割当のシェイプをどう扱うか。</summary>
    public enum UnassignedShapePolicy
    {
        /// <summary>テンプレートのバインディングをそのまま残す。</summary>
        KeepOriginal = 0,

        /// <summary>バインディングを削除する。</summary>
        Remove = 1,
    }

    /// <summary>
    /// テンプレート Prefab からの生成設定。
    /// テンプレートは Prefab アセットを直接指定する。出力の基準フォルダはテンプレートの解析時に自動で決まる。
    /// </summary>
    [Serializable]
    public class TemplateSettings
    {
        public const string DefaultPrefabAssetPath = "Assets/Syebun/9b_addFacials/FaceTracking/MA_UE_VRCFT_9b.prefab";
        private const string LastPrefabPrefKey = "Syebun.FaceTrackingAnimationEditor.TemplatePrefab";

        [Tooltip("テンプレート Prefab")]
        public GameObject prefab;

        // 旧形式（大本のフォルダ + 相対パス）。既存プロファイルの移行用にだけ読む。
        [SerializeField, HideInInspector] public string rootFolder = "";
        [SerializeField, HideInInspector] public string prefabPath = "";

        [Tooltip("出力先。この中にアバタールート名のフォルダを作って出力する。空欄なら <プロファイルの出力先>/<テンプレート名>")]
        public string outputFolder = "";

        [Tooltip("出力 Prefab 名（拡張子なし）。空欄なら <テンプレート名>_Generated")]
        public string outputPrefabName = "";

        [Tooltip("マッピングが未割当のシェイプの扱い")]
        public UnassignedShapePolicy unassignedShapePolicy = UnassignedShapePolicy.KeepOriginal;

        [Tooltip("生成時に、対象メッシュの現在のシェイプキーの値で更新・追加して作り直すクリップ名（テンプレートの「表情を無効化」用。空欄で無効）")]
        public string defaultFaceClipName = "F_Default";

        [Tooltip("FX コントローラーを「共通」「目周り」「口周り」の 3 つに分ける")]
        public bool splitEyeMouth = true;

        [Tooltip("目周りとみなすシェイプ名の接頭辞（テンプレート側のシェイプ名で判定。大小無視）")]
        public List<string> eyeShapePrefixes = new List<string> { "Eye", "Brow" };

        [Tooltip("分割時のファイル名の接尾辞（共通 / 目周り / 口周り）")]
        public string commonControllerSuffix = "_Common";

        public string eyeControllerSuffix = "_Eye";

        public string mouthControllerSuffix = "_Mouth";

        /// <summary>テンプレート Prefab。未設定なら旧形式の設定から読み込む。</summary>
        public GameObject ResolvePrefab()
        {
            if (prefab != null) return prefab;
            if (string.IsNullOrEmpty(prefabPath)) return null;
            var root = (rootFolder ?? "").Replace('\\', '/').TrimEnd('/');
            var rel = prefabPath.Replace('\\', '/').TrimStart('/');
            return AssetDatabase.LoadAssetAtPath<GameObject>(string.IsNullOrEmpty(root) ? rel : root + "/" + rel);
        }

        /// <summary>旧形式の設定を prefab に移す。移したら true。</summary>
        public bool MigrateLegacy()
        {
            if (prefab != null || string.IsNullOrEmpty(prefabPath)) return false;
            var resolved = ResolvePrefab();
            if (resolved == null) return false;
            prefab = resolved;
            rootFolder = "";
            prefabPath = "";
            return true;
        }

        public string PrefabAssetPath
        {
            get
            {
                var p = ResolvePrefab();
                return p != null ? AssetDatabase.GetAssetPath(p) : "";
            }
        }

        public string TemplateName
        {
            get
            {
                var p = ResolvePrefab();
                return p != null ? p.name : Path.GetFileNameWithoutExtension(prefabPath ?? "");
            }
        }

        public string ResolveOutputFolder(FaceTrackingProfile profile)
        {
            if (!string.IsNullOrEmpty(outputFolder)) return outputFolder.Replace('\\', '/').TrimEnd('/');
            return (profile.outputFolder ?? "Assets").Replace('\\', '/').TrimEnd('/') + "/" + ClipNamingRule.Sanitize(TemplateName);
        }

        /// <summary>実際の出力先: &lt;出力先&gt;/&lt;アバタールート名&gt;。</summary>
        public string ResolveOutputFolder(FaceTrackingProfile profile, string avatarName)
        {
            return ResolveOutputFolder(profile) + "/" + ClipNamingRule.Sanitize(avatarName);
        }

        public string ResolveOutputPrefabName()
        {
            return !string.IsNullOrEmpty(outputPrefabName) ? outputPrefabName : TemplateName + "_Generated";
        }

        /// <summary>最後に使ったテンプレート Prefab（新規プロファイルの既定値）。</summary>
        public static GameObject LastUsedPrefab
        {
            get
            {
                var guid = EditorPrefs.GetString(LastPrefabPrefKey, "");
                var path = string.IsNullOrEmpty(guid) ? "" : AssetDatabase.GUIDToAssetPath(guid);
                var p = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
                return p != null ? p : AssetDatabase.LoadAssetAtPath<GameObject>(DefaultPrefabAssetPath);
            }
            set
            {
                var path = value != null ? AssetDatabase.GetAssetPath(value) : "";
                EditorPrefs.SetString(LastPrefabPrefKey, string.IsNullOrEmpty(path) ? "" : AssetDatabase.AssetPathToGUID(path));
            }
        }
    }
}
