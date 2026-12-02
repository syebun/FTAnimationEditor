using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor
{
    /// <summary>
    /// 生成するクリップのファイル名・フォルダの決め方。
    /// 命名規則を変えたい場合はここを拡張する。
    /// </summary>
    [Serializable]
    public class ClipNamingRule
    {
        [Tooltip("クリップ名の先頭に付ける文字列")]
        public string prefix = "FT_";

        [Tooltip("正側クリップの末尾")]
        public string positiveSuffix = "";

        [Tooltip("負側クリップの末尾")]
        public string negativeSuffix = "_Neg";

        [Tooltip("ニュートラルクリップの末尾")]
        public string neutralSuffix = "_Zero";

        [Tooltip("グループ名（Eye / Mouth など）のサブフォルダに分けて出力する")]
        public bool useGroupSubfolder = true;

        public string GetClipName(ParameterMapping mapping, ClipKind kind)
        {
            string suffix;
            switch (kind)
            {
                case ClipKind.Negative: suffix = negativeSuffix; break;
                case ClipKind.Neutral: suffix = neutralSuffix; break;
                default: suffix = positiveSuffix; break;
            }

            return Sanitize(prefix + mapping.parameterName + suffix);
        }

        public string GetFolder(string baseFolder, ParameterMapping mapping)
        {
            var folder = (baseFolder ?? "Assets").Replace('\\', '/').TrimEnd('/');
            if (!useGroupSubfolder || string.IsNullOrEmpty(mapping.group)) return folder;
            return folder + "/" + Sanitize(mapping.group);
        }

        /// <summary>ファイル名に使えない文字を '_' に置き換える（'/' を含むパラメータ名対策）。</summary>
        public static string Sanitize(string name)
        {
            if (string.IsNullOrEmpty(name)) return "_";
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(name.Length);
            foreach (var c in name)
            {
                sb.Append(Array.IndexOf(invalid, c) >= 0 || c == '/' ? '_' : c);
            }
            return sb.ToString();
        }
    }
}
