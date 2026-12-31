using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Syebun.FaceTrackingAnimationEditor.Utility;
using Object = UnityEngine.Object;

namespace Syebun.FaceTrackingAnimationEditor.Templates
{
    /// <summary>
    /// テンプレート Prefab が参照するアニメーション関連アセットをすべて出力先にコピーし、コピー同士を参照させる。
    /// 変換済みのクリップ（clipMap）はコピーせず、変換後のものに差し替える。
    /// </summary>
    internal static class TemplateAssetCopier
    {
        /// <summary>SDK 付属のアセット（proxy_* など）は SDK 側が特別扱いするのでコピーしない。</summary>
        private const string ExcludedPathPrefix = "Packages/com.vrchat.";

        /// <returns>テンプレート側のオブジェクト → 出力側のオブジェクト（サブアセットを含む）</returns>
        public static Dictionary<Object, Object> CopyAll(
            string prefabPath, IReadOnlyDictionary<Motion, Motion> clipMap,
            string templateRoot, string outRoot, TemplateGenerationReport report)
        {
            var map = new Dictionary<Object, Object>();
            var usedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in clipMap)
            {
                map[pair.Key] = pair.Value;
                usedPaths.Add(AssetDatabase.GetAssetPath(pair.Value));
            }

            var copies = new List<KeyValuePair<string, string>>();
            foreach (var source in CollectAssetPaths(prefabPath, outRoot))
            {
                if (AssetDatabase.LoadMainAssetAtPath(source) is Motion motion && clipMap.ContainsKey(motion)) continue;
                var dest = ResolveDestPath(source, templateRoot, outRoot, usedPaths);
                AssetFolderUtility.EnsureFolder(Path.GetDirectoryName(dest));
                copies.Add(new KeyValuePair<string, string>(source, dest));
            }

            CopyFiles(copies);

            foreach (var copy in copies) AddObjects(copy.Key, copy.Value, map);

            for (var i = 0; i < copies.Count; i++)
            {
                var dest = copies[i].Value;
                var main = AssetDatabase.LoadMainAssetAtPath(dest);
                if (main == null)
                {
                    report.Errors.Add("コピーしたアセットを読み込めませんでした: " + dest);
                    continue;
                }
                TemplateGenerationService.MatchNameToFile(main, dest);

                if (main is AnimationClip || main is AvatarMask)
                {
                    report.CopiedAssets.Add(dest);
                    continue;
                }

                EditorUtility.DisplayProgressBar("テンプレート生成", "参照の差し替え: " + dest, (float)i / copies.Count);
                var replaced = ReplaceReferences(dest, map);
                report.ReplacedMotions += replaced;
                if (main is RuntimeAnimatorController) report.Controllers.Add($"{dest}（{replaced} 箇所）");
                else report.CopiedAssets.Add(dest);
            }
            return map;
        }

        private static IEnumerable<string> CollectAssetPaths(string prefabPath, string outRoot)
        {
            return AssetDatabase.GetDependencies(prefabPath, true)
                .Where(p => !p.StartsWith(ExcludedPathPrefix, StringComparison.OrdinalIgnoreCase))
                .Where(p => !p.StartsWith(outRoot + "/", StringComparison.OrdinalIgnoreCase))
                .Where(p => IsAnimationAsset(AssetDatabase.GetMainAssetTypeAtPath(p)))
                .OrderBy(p => p, StringComparer.Ordinal);
        }

        private static bool IsAnimationAsset(Type type)
        {
            return type != null
                   && (typeof(Motion).IsAssignableFrom(type)
                       || typeof(RuntimeAnimatorController).IsAssignableFrom(type)
                       || typeof(AvatarMask).IsAssignableFrom(type));
        }

        private static string ResolveDestPath(string source, string templateRoot, string outRoot, HashSet<string> usedPaths)
        {
            var isMotion = typeof(Motion).IsAssignableFrom(AssetDatabase.GetMainAssetTypeAtPath(source));
            var dest = TemplateGenerationService.MapPath(source, templateRoot, outRoot, isMotion ? "Animations/External" : "Animators/External");
            if (usedPaths.Add(dest)) return dest;

            // 基準フォルダ外の同名アセット。再生成しても同じ名前になるよう GUID で区別する
            var suffix = "_" + AssetDatabase.AssetPathToGUID(source).Substring(0, 8);
            dest = dest.Substring(0, dest.Length - Path.GetExtension(dest).Length) + suffix + Path.GetExtension(dest);
            usedPaths.Add(dest);
            return dest;
        }

        private static void CopyFiles(List<KeyValuePair<string, string>> copies)
        {
            // StartAssetEditing でまとめると、コピーしたアセットが取り込まれず読み込めないことがあるため 1 つずつ行う
            for (var i = 0; i < copies.Count; i++)
            {
                EditorUtility.DisplayProgressBar("テンプレート生成", copies[i].Value, (float)i / copies.Count);
                TemplateGenerationService.CopyAssetKeepingGuid(copies[i].Key, copies[i].Value);
            }
        }

        /// <summary>コピー元とコピー先のオブジェクトを、コピーしても変わらないローカル ID で対応付ける。</summary>
        private static void AddObjects(string sourcePath, string destPath, Dictionary<Object, Object> map)
        {
            var destById = new Dictionary<long, Object>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(destPath))
            {
                if (obj != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out _, out long id)) destById[id] = obj;
            }
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(sourcePath))
            {
                if (obj == null || map.ContainsKey(obj)) continue;
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out _, out long id) && destById.TryGetValue(id, out var dest)) map[obj] = dest;
            }
        }

        /// <returns>差し替えた参照の数</returns>
        private static int ReplaceReferences(string assetPath, Dictionary<Object, Object> map)
        {
            var total = 0;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (obj == null) continue;
                var count = 0;
                var so = new SerializedObject(obj);
                var it = so.GetIterator();
                var enterChildren = true;
                while (it.Next(enterChildren))
                {
                    enterChildren = it.propertyType != SerializedPropertyType.String;
                    if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var value = it.objectReferenceValue;
                    if (value == null || !map.TryGetValue(value, out var replacement)) continue;
                    it.objectReferenceValue = replacement;
                    count++;
                }
                if (count == 0) continue;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(obj);
                total += count;
            }
            return total;
        }
    }
}
