using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Syebun.FaceTrackingAnimationEditor.Matching;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Syebun.FaceTrackingAnimationEditor.Templates
{
    public sealed class TemplateGenerationReport
    {
        public readonly List<string> CreatedClips = new List<string>();
        public readonly List<string> UpdatedClips = new List<string>();
        public readonly List<AnimationClip> Clips = new List<AnimationClip>();
        public readonly List<string> Controllers = new List<string>();

        /// <summary>「関連アセットをすべてコピー」で、変換せずにそのままコピーしたクリップ・マスクなど（出力先のパス）。</summary>
        public readonly List<string> CopiedAssets = new List<string>();
        public readonly List<string> Warnings = new List<string>();
        public readonly List<string> Errors = new List<string>();
        public readonly TemplateTranslationLog Translation = new TemplateTranslationLog();
        public string PrefabPath;
        public GameObject Prefab;
        public int ReplacedMotions;
        public int ReplacedReferences;

        /// <summary>デフォルト状態を書き込んだクリップ（テンプレートのクリップ名）。</summary>
        public readonly SortedSet<string> DefaultStateClips = new SortedSet<string>();

        /// <summary>表情リセット用クリップ（F_Default）を作り直した結果。作り直していなければ null。</summary>
        public string DefaultFace;

        public bool HasError => Errors.Count > 0;

        public string Summary =>
            $"クリップ 作成 {CreatedClips.Count} / 更新 {UpdatedClips.Count}、コントローラー {Controllers.Count}（差し替え {ReplacedMotions} 箇所）、" +
            $"置換シェイプ {Translation.Remapped.Count} / 未割当 {Translation.Unassigned.Count}（リセット用 {Translation.UnassignedResetOnly.Count}）/ 無効 {Translation.Disabled.Count}" +
            (CopiedAssets.Count > 0 ? $"、そのままコピー {CopiedAssets.Count}" : "") +
            (DefaultStateClips.Count > 0 ? $"、デフォルト状態 {DefaultStateClips.Count} クリップ" : "") +
            (DefaultFace != null ? $"、{DefaultFace}" : "") +
            (HasError ? $"、エラー {Errors.Count}" : "");

        public string ToDetailString()
        {
            var sb = new StringBuilder(Summary).AppendLine();
            if (PrefabPath != null) sb.AppendLine("[Prefab] " + PrefabPath);
            foreach (var c in Controllers) sb.AppendLine("[Controller] " + c);
            foreach (var p in CopiedAssets) sb.AppendLine("[コピー] " + p);
            if (DefaultFace != null) sb.AppendLine("[表情リセット] " + DefaultFace);
            foreach (var p in CreatedClips) sb.AppendLine("[作成] " + p);
            foreach (var p in UpdatedClips) sb.AppendLine("[更新] " + p);
            if (Translation.Unassigned.Count > 0) sb.AppendLine("[未割当] " + string.Join(", ", Translation.Unassigned));
            if (Translation.Disabled.Count > 0) sb.AppendLine("[無効] " + string.Join(", ", Translation.Disabled));
            foreach (var w in Warnings) sb.AppendLine("[警告] " + w);
            foreach (var e in Errors) sb.AppendLine("[エラー] " + e);
            return sb.ToString();
        }
    }

    /// <summary>
    /// テンプレート Prefab をもとに、ブレンドシェイプのクリップをツールで変換したものに置き換えた
    /// Prefab / AnimatorController / クリップ一式を生成する。
    /// 出力はテンプレートの基準フォルダ（自動）からの相対構成を保つ。既存ファイルは GUID を保ったまま上書きする。
    /// </summary>
    public static class TemplateGenerationService
    {
        /// <param name="matchingRenderers">
        /// 自動マッチングの対象メッシュ（シーン上のアバター）。表情リセット用クリップ（F_Default）を、
        /// これらのメッシュの現在のシェイプキーの値で作り直すのに使う。null ならテンプレートの値のまま。
        /// </param>
        /// <param name="avatarName">アバタールート名。出力先の中にこの名前のフォルダを作って出力する。</param>
        public static TemplateGenerationReport Generate(FaceTrackingProfile profile, string avatarName, IReadOnlyList<RendererBlendShapes> matchingRenderers = null)
        {
            var report = new TemplateGenerationReport();
            if (!Prepare(profile, avatarName, report, out var analysis, out var templateRoot, out var outRoot)) return report;
            var settings = profile.template;

            try
            {
                var clipMap = GenerateClips(profile, analysis, templateRoot, outRoot, matchingRenderers, report);
                var assetMap = settings.copyAllAnimationAssets
                    ? TemplateAssetCopier.CopyAll(analysis.PrefabPath, clipMap, templateRoot, outRoot, report)
                    : GenerateControllers(analysis, clipMap, templateRoot, outRoot, report);
                GeneratePrefab(settings, assetMap, outRoot, report);
            }
            catch (Exception e)
            {
                report.Errors.Add(e.Message);
                Debug.LogException(e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.SaveAssets();
            }

            return report;
        }

        /// <summary>
        /// 表情リセット用クリップ（F_Default）だけを生成する。出力先は通常の生成と同じなので、
        /// 生成済みの Prefab / コントローラーは GUID を保ったまま新しい値を参照する。
        /// </summary>
        public static TemplateGenerationReport GenerateDefaultFaceClip(FaceTrackingProfile profile, string avatarName, IReadOnlyList<RendererBlendShapes> matchingRenderers)
        {
            var report = new TemplateGenerationReport();
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            var name = profile.template.defaultFaceClipName;
            if (string.IsNullOrEmpty(name))
            {
                report.Errors.Add("表情リセット用クリップ名が設定されていません。");
                return report;
            }
            if (matchingRenderers == null || matchingRenderers.Count == 0)
            {
                report.Errors.Add("アバター、または自動マッチングの対象メッシュが指定されていません。");
                return report;
            }
            if (!Prepare(profile, avatarName, report, out var analysis, out var templateRoot, out var outRoot)) return report;

            try
            {
                GenerateClips(profile, analysis, templateRoot, outRoot, matchingRenderers, report, clip => clip.name == name);
                if (report.Clips.Count == 0) CreateStandaloneDefaultFaceClip(name, outRoot, matchingRenderers, report);
            }
            catch (Exception e)
            {
                report.Errors.Add(e.Message);
                Debug.LogException(e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.SaveAssets();
            }
            return report;
        }

        /// <summary>
        /// テンプレートに表情リセット用クリップが無いとき、対象メッシュの全シェイプの現在値だけでクリップを作る
        /// （&lt;出力先&gt;/Animations/&lt;名前&gt;.anim。既にあれば中身を作り直して GUID を保つ）。
        /// </summary>
        private static void CreateStandaloneDefaultFaceClip(
            string name, string outRoot, IReadOnlyList<RendererBlendShapes> matchingRenderers, TemplateGenerationReport report)
        {
            var destPath = outRoot + "/Animations/" + ClipNamingRule.Sanitize(name) + ".anim";
            AssetFolderUtility.EnsureFolder(Path.GetDirectoryName(destPath));

            var dest = AssetDatabase.LoadAssetAtPath<AnimationClip>(destPath);
            var isNew = dest == null;
            if (isNew)
            {
                dest = new AnimationClip { name = name };
            }
            else
            {
                Undo.RecordObject(dest, "Face Tracking Default Face Clip");
                dest.ClearCurves();
            }

            report.DefaultFace = $"{name}: {DefaultFaceClipUpdater.Apply(dest, matchingRenderers)}";
            report.Warnings.Add($"テンプレートに '{name}' が無いため、対象メッシュの現在値だけで {destPath} を作りました");

            if (isNew)
            {
                AssetDatabase.CreateAsset(dest, destPath);
                report.CreatedClips.Add(destPath);
            }
            else
            {
                EditorUtility.SetDirty(dest);
                report.UpdatedClips.Add(destPath);
            }
            report.Clips.Add(dest);
        }

        /// <summary>テンプレートの解析と出力先の検証。失敗したら report にエラーを積んで false。</summary>
        private static bool Prepare(FaceTrackingProfile profile, string avatarName, TemplateGenerationReport report,
            out TemplateAnalysis analysis, out string templateRoot, out string outRoot)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            var settings = profile.template;
            analysis = null;
            templateRoot = null;
            outRoot = null;

            if (string.IsNullOrWhiteSpace(avatarName))
            {
                report.Errors.Add("アバタールートが指定されていません（出力先にアバタールート名のフォルダを作って出力するため）。");
                return false;
            }
            outRoot = AssetFolderUtility.Normalize(settings.ResolveOutputFolder(profile, avatarName.Trim()));

            var templatePrefab = settings.ResolvePrefab();
            if (templatePrefab == null)
            {
                report.Errors.Add("テンプレート Prefab が設定されていません。");
                return false;
            }

            analysis = TemplateAnalyzer.Analyze(templatePrefab);
            report.Warnings.AddRange(analysis.Warnings);
            if (!analysis.IsValid)
            {
                report.Errors.Add("テンプレート Prefab を読み込めませんでした: " + analysis.PrefabPath);
                return false;
            }

            templateRoot = analysis.RootFolder;
            var error = ValidateOutput(templateRoot, outRoot);
            if (error != null)
            {
                report.Errors.Add(error);
                return false;
            }
            return true;
        }

        /// <summary>
        /// テンプレートが動かすシェイプのうち、プロファイルにマッピングが無いものを追加する。
        /// renderers を渡すと同名シェイプを自動マッチングする。
        /// </summary>
        /// <returns>追加したマッピング数</returns>
        public static int AddTemplateShapesToProfile(
            FaceTrackingProfile profile,
            TemplateAnalysis analysis,
            IReadOnlyList<RendererBlendShapes> renderers,
            BlendShapeAutoMatcher matcher)
        {
            var added = 0;
            foreach (var shape in analysis.ShapeNames)
            {
                if (profile.FindMapping(shape) != null) continue;

                var definition = FaceTrackingParameterDefinition.Uni(shape, "Template", shape);
                var mapping = profile.GetOrAddMapping(definition);
                added++;

                if (renderers != null && renderers.Count > 0 && matcher != null
                    && matcher.TryFind(definition.PositiveCandidates, renderers, out var target))
                {
                    mapping.positiveTargets.Add(target);
                }
            }
            return added;
        }

        // ---- 各段階 ----------------------------------------------------------------

        /// <summary>有効なデフォルト状態の設定を、ニュートラルクリップ名 / それを共有するクリップ名で引けるようにする。</summary>
        private static void BuildDefaultStateLookup(
            FaceTrackingProfile profile, TemplateAnalysis analysis, TemplateGenerationReport reportForWarnings,
            out Dictionary<string, DefaultStateSetting> neutral, out Dictionary<string, List<DefaultStateSetting>> related)
        {
            neutral = new Dictionary<string, DefaultStateSetting>();
            related = new Dictionary<string, List<DefaultStateSetting>>();
            if (profile.defaultStates == null) return;

            foreach (var setting in profile.defaultStates)
            {
                if (setting == null || !setting.enabled || !setting.EnumerateTargets().Any()) continue;
                if (!analysis.NeutralClips.TryGetValue(setting.neutralClipName, out var sharing))
                {
                    reportForWarnings?.Warnings.Add($"デフォルト状態 '{setting.neutralClipName}' はテンプレートのニュートラルクリップに見つからないため使いません");
                    continue;
                }
                if (neutral.ContainsKey(setting.neutralClipName))
                {
                    reportForWarnings?.Warnings.Add($"デフォルト状態 '{setting.neutralClipName}' が重複しています（最初の枠だけ使います）");
                    continue;
                }

                neutral[setting.neutralClipName] = setting;
                foreach (var clip in sharing)
                {
                    if (!related.TryGetValue(clip, out var list)) related[clip] = list = new List<DefaultStateSetting>();
                    list.Add(setting);
                }
            }
        }

        private static Dictionary<Motion, Motion> GenerateClips(
            FaceTrackingProfile profile, TemplateAnalysis analysis, string templateRoot, string outRoot,
            IReadOnlyList<RendererBlendShapes> matchingRenderers, TemplateGenerationReport report,
            Func<AnimationClip, bool> filter = null)
        {
            var map = new Dictionary<Motion, Motion>();
            var clips = filter == null ? analysis.BlendShapeClips : analysis.BlendShapeClips.Where(filter).ToList();
            var defaultFaceName = profile.template.defaultFaceClipName;
            var defaultFaceFound = false;
            BuildDefaultStateLookup(profile, analysis, filter == null ? report : null, out var neutralSettings, out var relatedSettings);

            for (var i = 0; i < clips.Count; i++)
            {
                var source = clips[i];
                var destPath = MapPath(AssetDatabase.GetAssetPath(source), templateRoot, outRoot, "Animations/External");
                EditorUtility.DisplayProgressBar("テンプレート生成", destPath, (float)i / clips.Count);

                AssetFolderUtility.EnsureFolder(Path.GetDirectoryName(destPath));
                var dest = AssetDatabase.LoadAssetAtPath<AnimationClip>(destPath);
                var isNew = dest == null;
                if (isNew) dest = new AnimationClip { name = Path.GetFileNameWithoutExtension(destPath) };
                else Undo.RecordObject(dest, "Face Tracking Template Generate");

                TemplateClipTranslator.Translate(source, dest, profile, profile.template.unassignedShapePolicy, report.Translation);

                // デフォルト状態: ニュートラルクリップには設定値、それを共有するクリップには 0
                if (neutralSettings.TryGetValue(source.name, out var neutralSetting))
                {
                    if (DefaultStateApplier.ApplyNeutral(dest, neutralSetting) > 0) report.DefaultStateClips.Add(source.name);
                }
                if (relatedSettings.TryGetValue(source.name, out var related))
                {
                    var added = 0;
                    foreach (var setting in related) added += DefaultStateApplier.ApplyRelated(dest, setting);
                    if (added > 0) report.DefaultStateClips.Add(source.name);
                }

                // 表情リセット用クリップ（F_Default）は、対象メッシュの現在のシェイプキーの値で更新・追加する
                if (!string.IsNullOrEmpty(defaultFaceName) && source.name == defaultFaceName)
                {
                    defaultFaceFound = true;
                    if (matchingRenderers != null && matchingRenderers.Count > 0)
                    {
                        report.DefaultFace = $"{source.name}: {DefaultFaceClipUpdater.Apply(dest, matchingRenderers)}";
                    }
                    else
                    {
                        report.Warnings.Add($"アバター未指定、または対象メッシュが無いため、{source.name} はテンプレートの値のままです");
                    }
                }

                if (isNew)
                {
                    AssetDatabase.CreateAsset(dest, destPath);
                    report.CreatedClips.Add(destPath);
                }
                else
                {
                    EditorUtility.SetDirty(dest);
                    report.UpdatedClips.Add(destPath);
                }

                map[source] = dest;
                report.Clips.Add(dest);
            }

            if (filter == null && !string.IsNullOrEmpty(defaultFaceName) && !defaultFaceFound)
            {
                report.Warnings.Add($"テンプレートに表情リセット用クリップ '{defaultFaceName}' が見つかりません（ブレンドシェイプを動かすクリップだけが対象です）");
            }

            return map;
        }

        private static Dictionary<Object, Object> GenerateControllers(
            TemplateAnalysis analysis, Dictionary<Motion, Motion> clipMap,
            string templateRoot, string outRoot, TemplateGenerationReport report)
        {
            var map = new Dictionary<Object, Object>();

            foreach (var info in analysis.Controllers.Where(c => c.NeedsReplacement))
            {
                var sourcePath = AssetDatabase.GetAssetPath(info.Controller);
                var destPath = MapPath(sourcePath, templateRoot, outRoot, "Animators/External");
                AssetFolderUtility.EnsureFolder(Path.GetDirectoryName(destPath));

                CopyAssetKeepingGuid(sourcePath, destPath);
                var dest = AssetDatabase.LoadAssetAtPath<AnimatorController>(destPath);
                if (dest == null)
                {
                    report.Errors.Add("コントローラーのコピーに失敗しました: " + destPath);
                    continue;
                }

                MatchNameToFile(dest, destPath);

                var replaced = AnimatorMotionUtility.ReplaceMotions(dest, clipMap);
                report.ReplacedMotions += replaced;
                report.Controllers.Add($"{destPath}（{replaced} 箇所）");
                map[info.Controller] = dest;
            }

            return map;
        }

        private static void GeneratePrefab(
            TemplateSettings settings, Dictionary<Object, Object> assetMap,
            string outRoot, TemplateGenerationReport report)
        {
            var destPath = outRoot + "/" + ClipNamingRule.Sanitize(settings.ResolveOutputPrefabName()) + ".prefab";
            AssetFolderUtility.EnsureFolder(outRoot);

            var contents = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(settings.ResolvePrefab()));
            try
            {
                report.ReplacedReferences = SerializedReferenceUtility.ReplaceReferences(contents, assetMap);
                report.Prefab = PrefabUtility.SaveAsPrefabAsset(contents, destPath, out var success);
                if (!success) report.Errors.Add("Prefab の保存に失敗しました: " + destPath);
                report.PrefabPath = destPath;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        // ---- ヘルパー ----------------------------------------------------------------

        private static string ValidateOutput(string templateRoot, string outRoot)
        {
            if (!AssetFolderUtility.IsUnderAssets(outRoot)) return "出力先は Assets/ から始まるパスにしてください: " + outRoot;
            if (string.Equals(outRoot, "Assets", StringComparison.OrdinalIgnoreCase)) return "出力先に Assets 直下は指定できません。サブフォルダを指定してください。";
            if (string.Equals(templateRoot, "Assets", StringComparison.OrdinalIgnoreCase)) return null;
            if (string.Equals(outRoot, templateRoot, StringComparison.OrdinalIgnoreCase)
                || outRoot.StartsWith(templateRoot + "/", StringComparison.OrdinalIgnoreCase))
            {
                return "出力先をテンプレートのフォルダ内にはできません: " + outRoot;
            }
            return null;
        }

        /// <summary>テンプレートの基準フォルダ（自動）からの相対構成を保って出力先のパスにする。</summary>
        internal static string MapPath(string sourcePath, string templateRoot, string outRoot, string fallbackSubFolder)
        {
            if (sourcePath.StartsWith(templateRoot + "/", StringComparison.OrdinalIgnoreCase))
            {
                return outRoot + sourcePath.Substring(templateRoot.Length);
            }
            return outRoot + "/" + fallbackSubFolder + "/" + Path.GetFileName(sourcePath);
        }

        /// <summary>中身を上書きコピーするとコピー元の名前のままになるので、メインオブジェクトの名前をファイル名に揃える。</summary>
        internal static void MatchNameToFile(Object asset, string path)
        {
            var expectedName = Path.GetFileNameWithoutExtension(path);
            if (asset.name == expectedName) return;
            asset.name = expectedName;
            EditorUtility.SetDirty(asset);
        }

        /// <summary>コピー先が既にあれば中身だけ差し替えて GUID を保つ。</summary>
        internal static void CopyAssetKeepingGuid(string sourcePath, string destPath)
        {
            if (AssetDatabase.LoadMainAssetAtPath(destPath) == null)
            {
                if (!AssetDatabase.CopyAsset(sourcePath, destPath))
                {
                    throw new IOException($"コピーに失敗しました: {sourcePath} → {destPath}");
                }
                return;
            }

            var projectRoot = Path.GetDirectoryName(Application.dataPath);
            var text = File.ReadAllText(Path.Combine(projectRoot, sourcePath));
            File.WriteAllText(Path.Combine(projectRoot, destPath), RenameMainObject(text, Path.GetFileNameWithoutExtension(destPath)));
            AssetDatabase.ImportAsset(destPath, ImportAssetOptions.ForceUpdate);
        }

        private static readonly string[] MainObjectAnchors = { "!u!91 &9100000", "!u!74 &7400000", "!u!221 &22100000", "!u!319 &31900000" };

        /// <summary>
        /// テキスト形式のアセットで、メインオブジェクト（AnimationClip / AnimatorController / OverrideController / AvatarMask）の m_Name を書き換える。
        /// 見つからなければそのまま返す（読み込み後に名前を揃える処理で補う）。
        /// </summary>
        private static string RenameMainObject(string yaml, string newName)
        {
            // YAML のクォートが必要な名前は書き換えない
            if (string.IsNullOrEmpty(newName) || newName.Trim() != newName || newName.IndexOfAny(":#{}[],&*!|>'\"%@`".ToCharArray()) >= 0) return yaml;

            var header = MainObjectAnchors.Select(a => yaml.IndexOf(a, StringComparison.Ordinal)).FirstOrDefault(i => i >= 0);
            if (header <= 0) return yaml;
            var nameIndex = yaml.IndexOf("m_Name: ", header, StringComparison.Ordinal);
            var nextDoc = yaml.IndexOf("\n--- ", header, StringComparison.Ordinal);
            if (nameIndex < 0 || (nextDoc >= 0 && nameIndex > nextDoc)) return yaml;
            var valueStart = nameIndex + "m_Name: ".Length;
            var lineEnd = yaml.IndexOf('\n', valueStart);
            if (lineEnd < 0) lineEnd = yaml.Length;
            if (lineEnd > valueStart && yaml[lineEnd - 1] == '\r') lineEnd--;
            return yaml.Substring(0, valueStart) + newName + yaml.Substring(lineEnd);
        }
    }
}
