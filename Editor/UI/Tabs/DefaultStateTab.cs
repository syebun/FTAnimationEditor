using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Templates;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.UI.Tabs
{
    /// <summary>
    /// デフォルト状態の設定タブ。テンプレートのニュートラルクリップ（Eye_Closed_Neutral_Left など）ごとに 1 枠持ち、
    /// その BlendTree を共有するクリップ（Eye_Closed_Left など）全体で同じデフォルト値を使う。
    /// </summary>
    internal sealed class DefaultStateTab : IEditorTab
    {
        public string Title => L.TabDefaultState;
        public int Order => 3;

        private TemplateAnalysis _analysis;
        private string _analysisKey;
        private int _candidateIndex;
        private Vector2 _scroll;
        private readonly HashSet<string> _expanded = new HashSet<string>();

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

            EditorGUILayout.HelpBox(L.DefaultStateHelp, MessageType.None);

            var prefab = profile.template.ResolvePrefab();
            if (prefab == null)
            {
                EditorGUILayout.HelpBox(L.DefaultStateNeedTemplate, MessageType.Info);
                return;
            }

            var key = AssetDatabase.GetAssetPath(prefab);
            if (_analysis == null || _analysisKey != key)
            {
                _analysis = TemplateAnalyzer.Analyze(prefab);
                _analysisKey = key;
            }

            var so = context.SerializedProfile;
            so.Update();
            var listProp = so.FindProperty(nameof(FaceTrackingProfile.defaultStates));

            DrawAddRow(listProp, profile);
            EditorGUILayout.Space(4);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            for (var i = 0; i < listProp.arraySize; i++)
            {
                if (DrawSetting(context, listProp.GetArrayElementAtIndex(i)))
                {
                    listProp.DeleteArrayElementAtIndex(i);
                    break;
                }
            }
            if (listProp.arraySize == 0) EditorGUILayout.LabelField(L.DefaultStateEmpty, EditorStyles.centeredGreyMiniLabel);
            EditorGUILayout.EndScrollView();

            so.ApplyModifiedProperties();
        }

        // ---- 枠の追加 -------------------------------------------------------------

        private void DrawAddRow(SerializedProperty listProp, FaceTrackingProfile profile)
        {
            var used = new HashSet<string>(profile.defaultStates.Where(d => d != null).Select(d => d.neutralClipName));
            var candidates = _analysis.NeutralClips.Keys.Where(n => !used.Contains(n)).ToArray();

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(L.DefaultStateNeutralClip, GUILayout.Width(110f));
                using (new EditorGUI.DisabledScope(candidates.Length == 0))
                {
                    _candidateIndex = Mathf.Clamp(_candidateIndex, 0, Mathf.Max(0, candidates.Length - 1));
                    var labels = candidates.Length > 0 ? candidates : new[] { L.DefaultStateNoCandidate };
                    _candidateIndex = EditorGUILayout.Popup(_candidateIndex, labels);
                    if (GUILayout.Button(L.DefaultStateAdd, GUILayout.Width(50f)))
                    {
                        AddSetting(listProp, candidates[_candidateIndex]);
                    }
                    if (GUILayout.Button(L.DefaultStateAddAll, GUILayout.Width(80f)))
                    {
                        foreach (var name in candidates) AddSetting(listProp, name);
                    }
                }
                if (GUILayout.Button(L.Reanalyze, GUILayout.Width(70f))) _analysisKey = null;
            }
        }

        private void AddSetting(SerializedProperty listProp, string neutralClipName)
        {
            var index = listProp.arraySize;
            listProp.arraySize++;
            var element = listProp.GetArrayElementAtIndex(index);
            element.FindPropertyRelative(nameof(DefaultStateSetting.enabled)).boolValue = true;
            element.FindPropertyRelative(nameof(DefaultStateSetting.neutralClipName)).stringValue = neutralClipName;
            element.FindPropertyRelative(nameof(DefaultStateSetting.targets)).arraySize = 0;
            _expanded.Add(neutralClipName);
        }

        // ---- 枠 1 つ -------------------------------------------------------------

        /// <returns>削除が要求されたら true</returns>
        private bool DrawSetting(FaceTrackingEditorContext context, SerializedProperty element)
        {
            var enabledProp = element.FindPropertyRelative(nameof(DefaultStateSetting.enabled));
            var nameProp = element.FindPropertyRelative(nameof(DefaultStateSetting.neutralClipName));
            var targetsProp = element.FindPropertyRelative(nameof(DefaultStateSetting.targets));
            var name = nameProp.stringValue;
            _analysis.NeutralClips.TryGetValue(name, out var sharing);

            var remove = false;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    enabledProp.boolValue = EditorGUILayout.Toggle(enabledProp.boolValue, GUILayout.Width(16f));

                    var expanded = _expanded.Contains(name);
                    var next = EditorGUILayout.Foldout(expanded, name, true);
                    if (next != expanded)
                    {
                        if (next) _expanded.Add(name); else _expanded.Remove(name);
                    }

                    GUILayout.FlexibleSpace();
                    if (sharing == null)
                    {
                        GUILayout.Label(L.DefaultStateNotInTemplate, EditorStyles.miniLabel);
                    }
                    else
                    {
                        var count = 0;
                        for (var i = 0; i < targetsProp.arraySize; i++)
                        {
                            var shape = targetsProp.GetArrayElementAtIndex(i).FindPropertyRelative(nameof(BlendShapeTarget.blendShapeName)).stringValue;
                            if (!string.IsNullOrEmpty(shape)) count++;
                        }
                        GUILayout.Label(count > 0 ? $"{count} シェイプ / 共有 {sharing.Count} クリップ" : $"未設定 / 共有 {sharing.Count} クリップ", EditorStyles.miniLabel);
                    }

                    if (EditorGUIHelper.MiniButton("×")) remove = true;
                }

                if (_expanded.Contains(name) && !remove)
                {
                    var sharingText = sharing != null ? string.Join(", ", sharing) : "—";
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Space(16f);
                        EditorGUILayout.LabelField(L.DefaultStateSharing + sharingText, EditorStyles.wordWrappedMiniLabel);
                    }
                    BlendShapeTargetListGUI.Draw(context, targetsProp, L.DefaultStateTargets, L.DefaultStateTargetsTooltip);
                }
            }
            return remove;
        }
    }
}
