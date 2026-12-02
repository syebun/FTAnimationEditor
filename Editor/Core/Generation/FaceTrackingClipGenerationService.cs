using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Generation
{
    public sealed class GenerationReport
    {
        public readonly List<string> Created = new List<string>();
        public readonly List<string> Updated = new List<string>();
        public readonly List<string> Skipped = new List<string>();
        public readonly List<string> Errors = new List<string>();
        public readonly List<AnimationClip> Clips = new List<AnimationClip>();

        public bool HasError => Errors.Count > 0;

        public string Summary =>
            $"作成: {Created.Count} / 更新: {Updated.Count} / スキップ: {Skipped.Count} / エラー: {Errors.Count}";

        public string ToDetailString()
        {
            var sb = new StringBuilder(Summary).AppendLine();
            foreach (var p in Created) sb.AppendLine("[作成] " + p);
            foreach (var p in Updated) sb.AppendLine("[更新] " + p);
            foreach (var p in Skipped) sb.AppendLine("[スキップ] " + p);
            foreach (var p in Errors) sb.AppendLine("[エラー] " + p);
            return sb.ToString();
        }
    }

    /// <summary>
    /// プロファイル全体からクリップを一括生成する窓口。UI からはここだけを呼ぶ。
    /// </summary>
    public static class FaceTrackingClipGenerationService
    {
        private static List<IClipGenerator> _generators;

        /// <summary>プロジェクト内の生成器一覧（自動収集）。</summary>
        public static IReadOnlyList<IClipGenerator> Generators
        {
            get
            {
                if (_generators == null)
                {
                    _generators = TypeInstanceCollector.CreateInstances<IClipGenerator>()
                        .OrderBy(g => g.Order)
                        .ToList();
                }
                return _generators;
            }
        }

        /// <summary>書き込みは行わず、生成予定の設計図だけ作る（プレビュー用）。</summary>
        public static List<ClipBlueprint> BuildBlueprints(FaceTrackingProfile profile, IClipGenerator generator)
        {
            var context = new ClipGenerationContext(profile);
            var result = new List<ClipBlueprint>();

            foreach (var mapping in profile.mappings)
            {
                if (mapping == null || !mapping.enabled || !mapping.HasAnyTarget) continue;
                result.AddRange(generator.CreateBlueprints(mapping, context));
            }

            return result;
        }

        public static GenerationReport Generate(FaceTrackingProfile profile, IClipGenerator generator = null)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            generator = generator ?? Generators.FirstOrDefault() ?? new BlendShapeClipGenerator();

            var report = new GenerationReport();
            var blueprints = BuildBlueprints(profile, generator);
            if (blueprints.Count == 0) return report;

            // フォルダ作成は StartAssetEditing の外で行う
            foreach (var folder in blueprints.Select(b => b.Folder).Distinct())
            {
                AssetFolderUtility.EnsureFolder(folder);
            }

            AssetDatabase.StartAssetEditing();
            try
            {
                for (var i = 0; i < blueprints.Count; i++)
                {
                    var bp = blueprints[i];
                    EditorUtility.DisplayProgressBar("Face Tracking Animation", bp.AssetPath, (float)i / blueprints.Count);

                    try
                    {
                        var result = ClipAssetWriter.Write(bp, profile.generationSettings, out var clip);
                        switch (result)
                        {
                            case ClipWriteResult.Created: report.Created.Add(bp.AssetPath); break;
                            case ClipWriteResult.Updated: report.Updated.Add(bp.AssetPath); break;
                            default: report.Skipped.Add(bp.AssetPath); break;
                        }
                        if (clip != null) report.Clips.Add(clip);
                    }
                    catch (Exception e)
                    {
                        report.Errors.Add($"{bp.AssetPath}: {e.Message}");
                        Debug.LogException(e);
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
                AssetDatabase.SaveAssets();
            }

            return report;
        }
    }
}
