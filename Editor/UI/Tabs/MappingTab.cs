using System;
using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Matching;
using Syebun.FaceTrackingAnimationEditor.Standards;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.UI.Tabs
{
    /// <summary>
    /// 「パラメータ ⇔ ブレンドシェイプ」の対応を編集するタブ。
    /// </summary>
    internal sealed class MappingTab : IEditorTab
    {
        public string Title => L.TabMapping;
        public int Order => 0;

        private static readonly Color WarningColor = new Color(1f, 0.6f, 0.2f);
        private static readonly Color OkColor = new Color(0.4f, 0.8f, 0.4f);

        private BlendShapeAutoMatcher _matcher;
        private Vector2 _scroll;
        private Vector2 _rendererScroll;

        /// <summary>対象メッシュ一覧で一度に表示する最大行数。超えた分はスクロールで表示する。</summary>
        private const int MaxVisibleRenderers = 5;
        private string _search = "";
        private bool _onlyUnassigned;
        private bool _overwriteOnAutoMatch;
        private string _message;
        private readonly HashSet<string> _expanded = new HashSet<string>();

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

            // C# から直接書き換える操作は SerializedObject の Update より前に行う
            DrawStandardSection(context, profile);
            DrawFilterBar(context, profile);

            if (!string.IsNullOrEmpty(_message))
            {
                EditorGUILayout.HelpBox(_message, MessageType.None);
            }

            var so = context.SerializedProfile;
            so.Update();
            var mappingsProp = so.FindProperty(nameof(FaceTrackingProfile.mappings));

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            string currentGroup = null;
            for (var i = 0; i < mappingsProp.arraySize && i < profile.mappings.Count; i++)
            {
                var mapping = profile.mappings[i];
                if (!PassFilter(mapping)) continue;

                if (mapping.group != currentGroup)
                {
                    currentGroup = mapping.group;
                    EditorGUIHelper.Header(string.IsNullOrEmpty(currentGroup) ? "(グループなし)" : currentGroup);
                }

                if (DrawMapping(context, mappingsProp.GetArrayElementAtIndex(i), mapping))
                {
                    mappingsProp.DeleteArrayElementAtIndex(i);
                    break;
                }
            }
            EditorGUILayout.EndScrollView();

            if (GUILayout.Button(L.AddParameter))
            {
                AddEmptyMapping(mappingsProp);
            }

            so.ApplyModifiedProperties();
        }

        // ---- 上部: 規格・自動マッチング ----------------------------------------------

        private void DrawStandardSection(FaceTrackingEditorContext context, FaceTrackingProfile profile)
        {
            var standards = FaceTrackingStandardRegistry.All;
            var names = standards.Select(s => s.DisplayName).ToArray();
            var index = standards.ToList().FindIndex(s => s.Id == profile.standardId);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUI.BeginChangeCheck();
                var newIndex = EditorGUILayout.Popup(L.Standard, index, names);
                if (EditorGUI.EndChangeCheck() && newIndex >= 0)
                {
                    context.RecordProfile("Change Standard");
                    profile.standardId = standards[newIndex].Id;
                    context.CommitProfile();
                }

                var standard = context.CurrentStandard;
                if (standard == null)
                {
                    EditorGUILayout.HelpBox($"規格 '{profile.standardId}' が見つかりません", MessageType.Warning);
                }

                using (new EditorGUILayout.HorizontalScope())
                using (new EditorGUI.DisabledScope(standard == null))
                {
                    if (GUILayout.Button(L.InitFromStandard))
                    {
                        context.RecordProfile(L.InitFromStandard);
                        var before = profile.mappings.Count;
                        foreach (var def in standard.Parameters) profile.GetOrAddMapping(def);
                        context.CommitProfile();
                        _message = $"{profile.mappings.Count - before} 件のパラメータを追加しました";
                    }

                    using (new EditorGUI.DisabledScope(context.AvatarRoot == null || context.MatchingRenderers.Count == 0))
                    {
                        if (GUILayout.Button(L.AutoMatch))
                        {
                            context.RecordProfile(L.AutoMatch);
                            var report = _matcher.Apply(profile, standard, context.MatchingRenderers, _overwriteOnAutoMatch);
                            context.CommitProfile();
                            _message = report.ToString();
                        }
                        _overwriteOnAutoMatch = EditorGUILayout.ToggleLeft(L.OverwriteAssigned, _overwriteOnAutoMatch, GUILayout.Width(120f));
                    }
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(L.RemoveUnusedParameters, EditorStyles.miniButton))
                    {
                        var count = profile.mappings.Count(m => !m.HasAnyTarget);
                        if (count > 0 && EditorUtility.DisplayDialog(L.RemoveUnusedParameters, $"{count} 件を削除します。よろしいですか？", "OK", "キャンセル"))
                        {
                            context.RecordProfile(L.RemoveUnusedParameters);
                            profile.mappings.RemoveAll(m => !m.HasAnyTarget);
                            context.CommitProfile();
                        }
                    }

                    if (GUILayout.Button("シェイプ再読込", EditorStyles.miniButton, GUILayout.Width(90f)))
                    {
                        context.InvalidateRendererCache();
                    }
                }

                if (context.AvatarRoot == null)
                {
                    EditorGUILayout.HelpBox(L.NeedAvatar, MessageType.Info);
                }
                else
                {
                    DrawMatchingRendererSelection(context, profile);
                }
            }
        }

        /// <summary>自動マッチングの対象メッシュ（複数選択）。</summary>
        private void DrawMatchingRendererSelection(FaceTrackingEditorContext context, FaceTrackingProfile profile)
        {
            var renderers = context.Renderers;

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(L.MatchingRenderers, EditorStyles.miniBoldLabel);
                GUILayout.FlexibleSpace();
                var targetCount = context.MatchingRenderers.Count;
                GUILayout.Label($"対象 {targetCount} / {renderers.Count} メッシュ",
                    targetCount == 0 ? EditorGUIHelper.ColoredMiniLabel(WarningColor) : EditorStyles.miniLabel);
                if (GUILayout.Button(L.SelectAll, EditorStyles.miniButtonLeft, GUILayout.Width(60f)))
                {
                    context.RecordProfile(L.SelectAll);
                    foreach (var r in renderers)
                    {
                        if (!profile.matchingRendererPaths.Contains(r.Path)) profile.matchingRendererPaths.Add(r.Path);
                    }
                    context.CommitProfile();
                }
                if (GUILayout.Button(L.DeselectAll, EditorStyles.miniButtonRight, GUILayout.Width(60f)))
                {
                    context.RecordProfile(L.DeselectAll);
                    profile.matchingRendererPaths.Clear();
                    context.CommitProfile();
                }
            }

            // 6 個以上は最大 5 行分の高さに収めて、残りはスクロールで表示する
            var scrollable = renderers.Count > MaxVisibleRenderers;
            if (scrollable)
            {
                var rowHeight = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
                _rendererScroll = EditorGUILayout.BeginScrollView(_rendererScroll, GUILayout.Height(rowHeight * MaxVisibleRenderers + 4f));
            }

            foreach (var r in renderers)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(16f);
                    var selected = profile.matchingRendererPaths.Contains(r.Path);
                    var next = EditorGUILayout.ToggleLeft($"{r.Path}  ({r.BlendShapeNames.Length} シェイプ)", selected);
                    if (next == selected) continue;

                    context.RecordProfile(L.MatchingRenderers);
                    if (next) profile.matchingRendererPaths.Add(r.Path);
                    else profile.matchingRendererPaths.Remove(r.Path);
                    context.CommitProfile();
                }
            }

            if (scrollable) EditorGUILayout.EndScrollView();

            // 選択済みだがアバターに無いパス（メッシュ名変更・別アバターなど）
            var stale = profile.matchingRendererPaths.Where(p => renderers.All(r => r.Path != p)).ToList();
            if (stale.Count > 0)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.HelpBox("アバターに無いメッシュが選択されています: " + string.Join(", ", stale), MessageType.Warning);
                    if (GUILayout.Button(L.Clear, GUILayout.Width(60f)))
                    {
                        context.RecordProfile(L.MatchingRenderers);
                        profile.matchingRendererPaths.RemoveAll(stale.Contains);
                        context.CommitProfile();
                    }
                }
            }

            if (context.MatchingRenderers.Count == 0)
            {
                EditorGUILayout.HelpBox("対象メッシュが選択されていないため、自動マッチングできません。", MessageType.Warning);
            }
        }

        private void DrawFilterBar(FaceTrackingEditorContext context, FaceTrackingProfile profile)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
                _onlyUnassigned = GUILayout.Toggle(_onlyUnassigned, L.OnlyUnassigned, EditorStyles.toolbarButton, GUILayout.Width(70f));
                if (GUILayout.Button(L.ExpandAll, EditorStyles.toolbarButton, GUILayout.Width(60f)))
                {
                    foreach (var m in profile.mappings) _expanded.Add(m.parameterName);
                }
                if (GUILayout.Button(L.CollapseAll, EditorStyles.toolbarButton, GUILayout.Width(60f)))
                {
                    _expanded.Clear();
                }
            }
        }

        private bool PassFilter(ParameterMapping mapping)
        {
            if (mapping == null) return false;
            if (_onlyUnassigned && mapping.HasAnyTarget) return false;
            if (string.IsNullOrEmpty(_search)) return true;

            bool Hit(string s) => !string.IsNullOrEmpty(s) && s.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0;
            return Hit(mapping.parameterName) || Hit(mapping.group) || mapping.EnumerateAllTargets().Any(t => Hit(t.blendShapeName));
        }

        // ---- マッピング 1 件 ----------------------------------------------------------

        /// <returns>削除が要求されたら true</returns>
        private bool DrawMapping(FaceTrackingEditorContext context, SerializedProperty prop, ParameterMapping mapping)
        {
            var enabledProp = prop.FindPropertyRelative(nameof(ParameterMapping.enabled));
            var nameProp = prop.FindPropertyRelative(nameof(ParameterMapping.parameterName));
            var groupProp = prop.FindPropertyRelative(nameof(ParameterMapping.group));
            var rangeProp = prop.FindPropertyRelative(nameof(ParameterMapping.rangeType));
            var posProp = prop.FindPropertyRelative(nameof(ParameterMapping.positiveTargets));
            var negProp = prop.FindPropertyRelative(nameof(ParameterMapping.negativeTargets));

            var key = nameProp.stringValue;
            var expanded = _expanded.Contains(key);
            var remove = false;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var enabled = EditorGUILayout.Toggle(enabledProp.boolValue, GUILayout.Width(16f));
                    if (enabled != enabledProp.boolValue) enabledProp.boolValue = enabled;

                    var newExpanded = EditorGUILayout.Foldout(expanded, key, true);
                    if (newExpanded != expanded)
                    {
                        if (newExpanded) _expanded.Add(key); else _expanded.Remove(key);
                        expanded = newExpanded;
                    }

                    GUILayout.FlexibleSpace();
                    DrawStatus(context, mapping);

                    if (EditorGUIHelper.MiniButton("×")) remove = true;
                }

                if (expanded && !remove)
                {
                    using (new EditorGUI.IndentLevelScope())
                    {
                        var newName = EditorGUILayout.DelayedTextField("パラメータ名", nameProp.stringValue);
                        if (newName != nameProp.stringValue)
                        {
                            _expanded.Remove(key);
                            _expanded.Add(newName);
                            nameProp.stringValue = newName;
                        }
                        EditorGUILayout.PropertyField(groupProp, new GUIContent("グループ"));
                        EditorGUILayout.PropertyField(rangeProp, new GUIContent("値域"));
                    }

                    var bidirectional = rangeProp.enumValueIndex == (int)ParameterRangeType.Bidirectional;
                    BlendShapeTargetListGUI.Draw(context, posProp, bidirectional ? L.PositiveTargets : L.Targets);
                    if (bidirectional) BlendShapeTargetListGUI.Draw(context, negProp, L.NegativeTargets);
                }
            }

            return remove;
        }

        private static void DrawStatus(FaceTrackingEditorContext context, ParameterMapping mapping)
        {
            var targets = mapping.EnumerateAllTargets().ToList();
            if (targets.Count == 0)
            {
                GUILayout.Label("未割当", EditorStyles.miniLabel);
                return;
            }

            var missing = targets.Count(t => context.Exists(t.rendererPath, t.blendShapeName) == false);
            if (missing > 0)
            {
                GUILayout.Label($"⚠ {missing} 件見つかりません", EditorGUIHelper.ColoredMiniLabel(WarningColor));
            }
            else
            {
                GUILayout.Label($"{targets.Count} シェイプ", EditorGUIHelper.ColoredMiniLabel(OkColor));
            }
        }

        private static void AddEmptyMapping(SerializedProperty mappingsProp)
        {
            var index = mappingsProp.arraySize;
            mappingsProp.arraySize++;
            var element = mappingsProp.GetArrayElementAtIndex(index);
            element.FindPropertyRelative(nameof(ParameterMapping.enabled)).boolValue = true;
            element.FindPropertyRelative(nameof(ParameterMapping.parameterName)).stringValue = "NewParameter" + index;
            element.FindPropertyRelative(nameof(ParameterMapping.group)).stringValue = "Custom";
            element.FindPropertyRelative(nameof(ParameterMapping.rangeType)).enumValueIndex = 0;
            element.FindPropertyRelative(nameof(ParameterMapping.positiveTargets)).arraySize = 0;
            element.FindPropertyRelative(nameof(ParameterMapping.negativeTargets)).arraySize = 0;
        }
    }
}
