using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Generation;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.UI.Tabs
{
    /// <summary>
    /// 出力設定と一括生成のタブ。
    /// </summary>
    internal sealed class GenerateTab : IEditorTab
    {
        public string Title => L.TabGenerate;
        public int Order => 10;

        private struct PreviewItem
        {
            public ClipBlueprint Blueprint;
            public bool Exists;
        }

        private int _generatorIndex;
        private List<PreviewItem> _preview;
        private bool _showPreview = true;
        private Vector2 _scroll;
        private GenerationReport _lastReport;
        private string _message;

        public void OnEnable(FaceTrackingEditorContext context)
        {
        }

        public void OnGUI(FaceTrackingEditorContext context)
        {
            var profile = context.Profile;
            if (profile == null)
            {
                EditorGUILayout.HelpBox(L.NeedProfile, MessageType.Info);
                return;
            }

            var so = context.SerializedProfile;
            so.Update();
            DrawSettings(so);
            so.ApplyModifiedProperties();

            var generators = FaceTrackingClipGenerationService.Generators;
            if (generators.Count == 0)
            {
                EditorGUILayout.HelpBox("IClipGenerator の実装が見つかりません", MessageType.Error);
                return;
            }
            _generatorIndex = Mathf.Clamp(_generatorIndex, 0, generators.Count - 1);
            if (generators.Count > 1)
            {
                _generatorIndex = EditorGUILayout.Popup(L.Generator, _generatorIndex, generators.Select(g => g.DisplayName).ToArray());
            }
            var generator = generators[_generatorIndex];

            EditorGUILayout.Space(6);
            var folderValid = AssetFolderUtility.IsUnderAssets(profile.outputFolder);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(L.Preview, GUILayout.Height(28f)))
                {
                    BuildPreview(profile, generator);
                }

                using (new EditorGUI.DisabledScope(!folderValid))
                {
                    if (GUILayout.Button(L.Generate, GUILayout.Height(28f)))
                    {
                        Generate(profile, generator);
                    }
                }
            }

            DrawReport(context);
            DrawPreview();
        }

        private static void DrawSettings(SerializedObject so)
        {
            EditorGUIHelper.Header(L.OutputFolder);
            var outputProp = so.FindProperty(nameof(FaceTrackingProfile.outputFolder));
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(outputProp, GUIContent.none);
                if (GUILayout.Button(L.Browse, GUILayout.Width(50f)))
                {
                    var absolute = EditorUtility.OpenFolderPanel(L.OutputFolder, AssetFolderUtility.GetBrowseStartFolder(outputProp.stringValue, so.targetObject), "");
                    if (!string.IsNullOrEmpty(absolute))
                    {
                        var relative = AssetFolderUtility.ToProjectRelative(absolute);
                        if (relative != null) outputProp.stringValue = relative;
                        else EditorUtility.DisplayDialog(L.OutputFolder, "プロジェクトの Assets フォルダ内を選択してください", "OK");
                    }
                }
            }
            if (!AssetFolderUtility.IsUnderAssets(outputProp.stringValue))
            {
                EditorGUILayout.HelpBox("出力先は Assets/ から始まるパスにしてください", MessageType.Error);
            }

            EditorGUIHelper.Header(L.Naming);
            var naming = so.FindProperty(nameof(FaceTrackingProfile.namingRule));
            Field(naming, nameof(ClipNamingRule.prefix), "接頭辞");
            Field(naming, nameof(ClipNamingRule.positiveSuffix), "接尾辞 (正側)");
            Field(naming, nameof(ClipNamingRule.negativeSuffix), "接尾辞 (負側)");
            Field(naming, nameof(ClipNamingRule.neutralSuffix), "接尾辞 (ニュートラル)");
            Field(naming, nameof(ClipNamingRule.useGroupSubfolder), "グループ別フォルダ");

            EditorGUIHelper.Header(L.Options);
            var settings = so.FindProperty(nameof(FaceTrackingProfile.generationSettings));
            Field(settings, nameof(ClipGenerationSettings.generateNeutralClip), "ニュートラルクリップ");
            Field(settings, nameof(ClipGenerationSettings.includeCounterpartZeroKeys), "反対側を 0 で記録");
            Field(settings, nameof(ClipGenerationSettings.overwriteExisting), "既存クリップを上書き");
            Field(settings, nameof(ClipGenerationSettings.frameRate), "フレームレート");
        }

        private static void Field(SerializedProperty parent, string name, string label)
        {
            var prop = parent.FindPropertyRelative(name);
            EditorGUILayout.PropertyField(prop, new GUIContent(label, prop.tooltip));
        }

        private void BuildPreview(FaceTrackingProfile profile, IClipGenerator generator)
        {
            _preview = FaceTrackingClipGenerationService.BuildBlueprints(profile, generator)
                .Select(bp => new PreviewItem
                {
                    Blueprint = bp,
                    Exists = AssetDatabase.LoadAssetAtPath<AnimationClip>(bp.AssetPath) != null,
                })
                .ToList();
            _showPreview = true;
        }

        private void Generate(FaceTrackingProfile profile, IClipGenerator generator)
        {
            var count = FaceTrackingClipGenerationService.BuildBlueprints(profile, generator).Count;
            if (count == 0)
            {
                _message = "生成対象がありません（マッピングタブでシェイプを割り当ててください）";
                _lastReport = null;
                return;
            }

            _lastReport = FaceTrackingClipGenerationService.Generate(profile, generator);
            _message = null;
            _preview = null;
            Debug.Log("[FaceTrackingAnimationEditor] " + _lastReport.ToDetailString());
        }

        private void DrawReport(FaceTrackingEditorContext context)
        {
            if (!string.IsNullOrEmpty(_message))
            {
                EditorGUILayout.HelpBox(_message, MessageType.Warning);
            }

            if (_lastReport == null) return;

            EditorGUILayout.HelpBox(_lastReport.Summary + "\n（詳細はコンソール）", _lastReport.HasError ? MessageType.Error : MessageType.Info);

            if (_lastReport.Clips.Count > 0 && GUILayout.Button(L.SendToBatchEdit))
            {
                foreach (var clip in _lastReport.Clips)
                {
                    if (clip != null && !context.BatchTargetClips.Contains(clip)) context.BatchTargetClips.Add(clip);
                }
                _message = $"{_lastReport.Clips.Count} 件を一括編集タブに追加しました";
            }
        }

        private void DrawPreview()
        {
            if (_preview == null) return;

            var overwriteCount = _preview.Count(p => p.Exists);
            _showPreview = EditorGUILayout.Foldout(_showPreview, $"プレビュー: {_preview.Count} クリップ（うち既存 {overwriteCount}）", true);
            if (!_showPreview) return;

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var item in _preview)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(item.Blueprint.AssetPath, EditorStyles.miniLabel);
                    GUILayout.Label($"{item.Blueprint.Keys.Count} keys{(item.Exists ? " / 既存" : "")}", EditorStyles.miniLabel, GUILayout.Width(100f));
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
