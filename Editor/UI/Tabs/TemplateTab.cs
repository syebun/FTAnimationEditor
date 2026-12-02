using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Matching;
using Syebun.FaceTrackingAnimationEditor.Templates;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.UI.Tabs
{
    /// <summary>
    /// テンプレート Prefab をもとに、ブレンドシェイプのクリップを置き換えた Prefab 一式を生成するタブ。
    /// </summary>
    internal sealed class TemplateTab : IEditorTab
    {
        public string Title => L.TabTemplate;
        public int Order => 5;

        private static readonly Color WarningColor = new Color(1f, 0.6f, 0.2f);

        private BlendShapeAutoMatcher _matcher;
        private string _analysisKey;
        private TemplateAnalysis _analysis;
        private TemplateGenerationReport _report;
        private string _message;
        private bool _showShapes;
        private Vector2 _shapeScroll;

        public void OnEnable(FaceTrackingEditorContext context)
        {
            _matcher = new BlendShapeAutoMatcher();
        }

        public void OnGUI(FaceTrackingEditorContext context)
        {
            var profile = context.Profile;
            if (profile == null)
            {
                EditorGUILayout.HelpBox(L.NeedProfile, MessageType.Info);
                return;
            }

            if (profile.template.MigrateLegacy()) EditorUtility.SetDirty(profile);
            var so = context.SerializedProfile;
            so.Update();
            var templateProp = so.FindProperty(nameof(FaceTrackingProfile.template));
            DrawSource(templateProp);
            DrawOutput(context, profile, templateProp);
            so.ApplyModifiedProperties();

            EnsureAnalysis(profile.template);
            DrawAnalysis(context, profile);
            DrawGenerate(context, profile);
        }

        // ---- テンプレートの指定 -------------------------------------------------------

        private void DrawSource(SerializedProperty templateProp)
        {
            EditorGUIHelper.Header(L.TemplateSource);
            var prefabProp = templateProp.FindPropertyRelative(nameof(TemplateSettings.prefab));

            var current = prefabProp.objectReferenceValue as GameObject;
            var picked = (GameObject)EditorGUILayout.ObjectField(
                new GUIContent(L.TemplatePrefab, prefabProp.tooltip), current, typeof(GameObject), false);
            if (picked != current)
            {
                if (picked == null || TemplateAnalyzer.IsPrefabAsset(picked))
                {
                    prefabProp.objectReferenceValue = picked;
                    if (picked != null) TemplateSettings.LastUsedPrefab = picked;
                    _analysisKey = null;
                }
                else
                {
                    EditorUtility.DisplayDialog(L.TemplatePrefab, L.NotPrefabAsset, "OK");
                }
            }

            if (prefabProp.objectReferenceValue == null) return;
            var root = _analysis != null && _analysis.IsValid ? _analysis.RootFolder : "";
            EditorGUILayout.LabelField(new GUIContent(L.TemplateRoot, L.TemplateRootTooltip), new GUIContent(root, root));
        }

        private static void DrawOutput(FaceTrackingEditorContext context, FaceTrackingProfile profile, SerializedProperty templateProp)
        {
            EditorGUIHelper.Header(L.OutputFolder);
            var outProp = templateProp.FindPropertyRelative(nameof(TemplateSettings.outputFolder));
            var nameProp = templateProp.FindPropertyRelative(nameof(TemplateSettings.outputPrefabName));
            var policyProp = templateProp.FindPropertyRelative(nameof(TemplateSettings.unassignedShapePolicy));

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(outProp, new GUIContent(L.OutputFolder, outProp.tooltip));
                if (GUILayout.Button(L.Browse, GUILayout.Width(50f)))
                {
                    var absolute = EditorUtility.OpenFolderPanel(L.OutputFolder, profile.template.ResolveOutputFolder(profile), "");
                    var relative = AssetFolderUtility.ToProjectRelative(absolute);
                    if (relative != null) outProp.stringValue = relative;
                }
            }
            EditorGUILayout.PropertyField(nameProp, new GUIContent(L.OutputPrefabName, nameProp.tooltip));
            EditorGUILayout.PropertyField(policyProp, new GUIContent(L.UnassignedPolicy, policyProp.tooltip));

            var defaultFaceProp = templateProp.FindPropertyRelative(nameof(TemplateSettings.defaultFaceClipName));
            EditorGUILayout.PropertyField(defaultFaceProp, new GUIContent(L.DefaultFaceClip, defaultFaceProp.tooltip));

            var splitProp = templateProp.FindPropertyRelative(nameof(TemplateSettings.splitEyeMouth));
            EditorGUILayout.PropertyField(splitProp, new GUIContent(L.SplitEyeMouth, splitProp.tooltip));
            if (splitProp.boolValue)
            {
                using (new EditorGUI.IndentLevelScope())
                {
                    var prefixesProp = templateProp.FindPropertyRelative(nameof(TemplateSettings.eyeShapePrefixes));
                    EditorGUILayout.PropertyField(prefixesProp, new GUIContent(L.EyeShapePrefixes, prefixesProp.tooltip), true);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        var commonSuffix = templateProp.FindPropertyRelative(nameof(TemplateSettings.commonControllerSuffix));
                        var eyeSuffix = templateProp.FindPropertyRelative(nameof(TemplateSettings.eyeControllerSuffix));
                        var mouthSuffix = templateProp.FindPropertyRelative(nameof(TemplateSettings.mouthControllerSuffix));
                        EditorGUILayout.PrefixLabel(new GUIContent(L.SplitSuffix, commonSuffix.tooltip));
                        using (new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel))
                        {
                            commonSuffix.stringValue = EditorGUILayout.TextField(commonSuffix.stringValue);
                            eyeSuffix.stringValue = EditorGUILayout.TextField(eyeSuffix.stringValue);
                            mouthSuffix.stringValue = EditorGUILayout.TextField(mouthSuffix.stringValue);
                        }
                    }
                }
            }

            var settings = profile.template;
            var avatarFolder = context.AvatarRoot != null ? ClipNamingRule.Sanitize(context.AvatarRoot.name) : L.AvatarNamePlaceholder;
            EditorGUILayout.LabelField("→ " + settings.ResolveOutputFolder(profile) + "/" + avatarFolder + "/" + settings.ResolveOutputPrefabName() + ".prefab", EditorStyles.miniLabel);
        }

        // ---- 解析 ------------------------------------------------------------------

        private void EnsureAnalysis(TemplateSettings settings)
        {
            var key = settings.PrefabAssetPath;
            if (_analysis != null && _analysisKey == key) return;
            _analysisKey = key;
            _analysis = TemplateAnalyzer.Analyze(settings.ResolvePrefab());
        }

        private void DrawAnalysis(FaceTrackingEditorContext context, FaceTrackingProfile profile)
        {
            EditorGUIHelper.Header(L.TemplateAnalysis);
            if (_analysis == null || !_analysis.IsValid)
            {
                EditorGUILayout.HelpBox("テンプレート Prefab を選択してください", MessageType.Info);
                return;
            }

            var target = _analysis.Controllers.Count(c => c.NeedsReplacement);
            EditorGUILayout.LabelField($"コントローラー {_analysis.Controllers.Count}（置き換え対象 {target}） / ブレンドシェイプのクリップ {_analysis.BlendShapeClips.Count} / 動かすシェイプ {_analysis.ShapeNames.Count}");

            // シェイプごとの状態
            var noMapping = new List<string>();
            var unassigned = new List<string>();
            var disabled = new List<string>();
            var missing = new List<string>();
            foreach (var shape in _analysis.ShapeNames)
            {
                var m = profile.FindMapping(shape);
                if (m == null) noMapping.Add(shape);
                else if (!m.enabled) disabled.Add(shape);
                else if (!m.positiveTargets.Any(t => t != null && t.IsValid)) unassigned.Add(shape);
                else if (m.positiveTargets.Any(t => context.Exists(t.rendererPath, t.blendShapeName) == false)) missing.Add(shape);
            }
            var mapped = _analysis.ShapeNames.Count - noMapping.Count - unassigned.Count - disabled.Count;
            EditorGUILayout.LabelField($"割当済み {mapped}（うちアバターに無い {missing.Count}） / マッピング無し {noMapping.Count} / 未割当 {unassigned.Count} / 無効 {disabled.Count}");

            foreach (var w in _analysis.Warnings) EditorGUILayout.HelpBox(w, MessageType.Warning);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(noMapping.Count == 0))
                {
                    if (GUILayout.Button($"{L.AddTemplateShapes}（{noMapping.Count}）"))
                    {
                        context.RecordProfile(L.AddTemplateShapes);
                        var added = TemplateGenerationService.AddTemplateShapesToProfile(profile, _analysis, context.MatchingRenderers, _matcher);
                        context.CommitProfile();
                        _message = $"{added} 件のパラメータを追加しました（グループ: Template）" +
                                   (context.AvatarRoot == null ? "。アバター未指定のため割り当ては行っていません" : "");
                    }
                }
                if (GUILayout.Button(L.Reanalyze, GUILayout.Width(70f))) _analysisKey = null;
            }

            if (!string.IsNullOrEmpty(_message)) EditorGUILayout.HelpBox(_message, MessageType.None);

            var problemCount = noMapping.Count + unassigned.Count + disabled.Count + missing.Count;
            if (problemCount == 0) return;

            _showShapes = EditorGUILayout.Foldout(_showShapes, $"要確認のシェイプ（{problemCount}）", true);
            if (!_showShapes) return;

            _shapeScroll = EditorGUILayout.BeginScrollView(_shapeScroll, GUILayout.MaxHeight(140f));
            DrawShapeList("マッピング無し", noMapping);
            DrawShapeList("未割当", unassigned);
            DrawShapeList("無効", disabled);
            DrawShapeList("アバターに無い", missing);
            EditorGUILayout.EndScrollView();
        }

        private void DrawShapeList(string label, List<string> shapes)
        {
            if (shapes.Count == 0) return;
            EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);
            foreach (var s in shapes)
            {
                EditorGUILayout.LabelField("    " + s + "  (" + _analysis.ShapePaths[s] + ")", EditorGUIHelper.ColoredMiniLabel(WarningColor));
            }
        }

        // ---- 生成 ------------------------------------------------------------------

        /// <summary>表情リセット用クリップ（F_Default）をどう作り直すかの案内。</summary>
        private static void DrawDefaultFaceInfo(FaceTrackingEditorContext context, FaceTrackingProfile profile)
        {
            var name = profile.template.defaultFaceClipName;
            if (string.IsNullOrEmpty(name)) return;

            if (context.AvatarRoot == null) return; // 生成ボタン側で案内する

            var targets = context.MatchingRenderers;
            if (targets.Count == 0)
            {
                EditorGUILayout.HelpBox($"自動マッチングの対象メッシュが無いため、{name} はテンプレートの値のまま生成されます。", MessageType.Warning);
                return;
            }

            EditorGUILayout.HelpBox(
                $"{name} は、対象メッシュ（{string.Join(", ", targets.Select(r => r.Path))}）の現在のシェイプキーの値で更新・追加して作り直します。",
                MessageType.Info);
        }

        private void DrawGenerate(FaceTrackingEditorContext context, FaceTrackingProfile profile)
        {
            EditorGUILayout.Space(6);
            DrawDefaultFaceInfo(context, profile);

            if (context.AvatarRoot == null) EditorGUILayout.HelpBox(L.NeedAvatarForOutput, MessageType.Warning);

            using (new EditorGUI.DisabledScope(_analysis == null || !_analysis.IsValid || context.AvatarRoot == null))
            {
                if (GUILayout.Button(L.GenerateFromTemplate, GUILayout.Height(30f)))
                {
                    _report = TemplateGenerationService.Generate(profile, context.AvatarRoot.name, context.MatchingRenderers);
                    _analysisKey = null;
                    Debug.Log("[FaceTrackingAnimationEditor] " + _report.ToDetailString());
                    if (_report.Prefab != null) EditorGUIUtility.PingObject(_report.Prefab);
                }
            }

            var defaultFaceName = profile.template.defaultFaceClipName;
            var canDefaultFace = _analysis != null && _analysis.IsValid && !string.IsNullOrEmpty(defaultFaceName)
                                 && context.AvatarRoot != null && context.MatchingRenderers.Count > 0;
            using (new EditorGUI.DisabledScope(!canDefaultFace))
            {
                var label = string.IsNullOrEmpty(defaultFaceName) ? L.GenerateDefaultFaceOnly : $"{L.GenerateDefaultFaceOnly}（{defaultFaceName}）";
                if (GUILayout.Button(new GUIContent(label, L.GenerateDefaultFaceOnlyTooltip)))
                {
                    _report = TemplateGenerationService.GenerateDefaultFaceClip(profile, context.AvatarRoot.name, context.MatchingRenderers);
                    Debug.Log("[FaceTrackingAnimationEditor] " + _report.ToDetailString());
                    if (_report.Clips.Count > 0) EditorGUIUtility.PingObject(_report.Clips[0]);
                    foreach (var w in _report.Warnings) Debug.LogWarning("[FaceTrackingAnimationEditor] " + w);
                }
            }

            if (_report == null) return;

            EditorGUILayout.HelpBox(_report.Summary + "\n（詳細はコンソール）", _report.HasError ? MessageType.Error : MessageType.Info);
            foreach (var e in _report.Errors) EditorGUILayout.HelpBox(e, MessageType.Error);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(_report.Prefab == null))
                {
                    if (GUILayout.Button(L.SelectPrefab))
                    {
                        Selection.activeObject = _report.Prefab;
                        EditorGUIUtility.PingObject(_report.Prefab);
                    }
                }
                using (new EditorGUI.DisabledScope(_report.Clips.Count == 0))
                {
                    if (GUILayout.Button(L.SendToBatchEdit))
                    {
                        foreach (var clip in _report.Clips)
                        {
                            if (clip != null && !context.BatchTargetClips.Contains(clip)) context.BatchTargetClips.Add(clip);
                        }
                        _message = $"{_report.Clips.Count} 件を一括編集タブに追加しました";
                    }
                }
            }
        }
    }
}
