using System.Collections.Generic;
using Syebun.FaceTrackingAnimationEditor.Matching;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.UI
{
    /// <summary>
    /// BlendShapeTarget のリスト（SerializedProperty）を編集する共通 GUI。
    /// マッピングのターゲットとデフォルト状態の枠で共用する。
    /// </summary>
    internal static class BlendShapeTargetListGUI
    {
        /// <summary>ターゲット一覧（レンダラー / シェイプ / ウェイト）と追加ボタンを描く。</summary>
        public static void Draw(FaceTrackingEditorContext context, SerializedProperty listProp, string label, string tooltip = null)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(16f);
                EditorGUILayout.LabelField(new GUIContent(label, tooltip), EditorStyles.miniBoldLabel);
            }

            for (var i = 0; i < listProp.arraySize; i++)
            {
                var element = listProp.GetArrayElementAtIndex(i);
                var pathProp = element.FindPropertyRelative(nameof(BlendShapeTarget.rendererPath));
                var shapeProp = element.FindPropertyRelative(nameof(BlendShapeTarget.blendShapeName));
                var weightProp = element.FindPropertyRelative(nameof(BlendShapeTarget.weight));

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(24f);
                    EditorGUIHelper.StringPopup(pathProp, context.RendererPaths, GUILayout.Width(130f));

                    var renderer = context.FindRenderer(pathProp.stringValue);
                    EditorGUIHelper.StringPopup(shapeProp, renderer?.BlendShapeNames, GUILayout.MinWidth(120f));

                    var weight = EditorGUILayout.Slider(weightProp.floatValue, 0f, 100f, GUILayout.Width(140f));
                    if (!Mathf.Approximately(weight, weightProp.floatValue)) weightProp.floatValue = weight;

                    if (EditorGUIHelper.MiniButton("×"))
                    {
                        listProp.DeleteArrayElementAtIndex(i);
                        break;
                    }
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(24f);
                if (GUILayout.Button(L.AddTarget, EditorStyles.miniButton, GUILayout.Width(110f)))
                {
                    var index = listProp.arraySize;
                    listProp.arraySize++;
                    var element = listProp.GetArrayElementAtIndex(index);
                    var paths = context.RendererPaths;
                    element.FindPropertyRelative(nameof(BlendShapeTarget.rendererPath)).stringValue = paths.Length > 0 ? paths[0] : "Body";
                    element.FindPropertyRelative(nameof(BlendShapeTarget.blendShapeName)).stringValue = "";
                    element.FindPropertyRelative(nameof(BlendShapeTarget.weight)).floatValue = 100f;
                }

                var matching = context.AvatarRoot != null ? context.MatchingRenderers : null;
                using (new EditorGUI.DisabledScope(matching == null || matching.Count == 0))
                {
                    if (GUILayout.Button(new GUIContent(L.AddCurrentShapes, L.AddCurrentShapesTooltip), EditorStyles.miniButton, GUILayout.Width(130f)))
                    {
                        AddCurrentNonZeroShapes(listProp, matching);
                    }
                }
            }
        }

        /// <summary>
        /// 自動マッチングの対象メッシュで現在 0 以外になっているシェイプを、その値をウェイトにしてターゲットへ追加する。
        /// 既にあるターゲットはウェイトだけ現在値に更新する。負の値は表せないので除外する。
        /// </summary>
        public static void AddCurrentNonZeroShapes(SerializedProperty listProp, IReadOnlyList<RendererBlendShapes> renderers)
        {
            var existing = new Dictionary<string, SerializedProperty>();
            for (var i = 0; i < listProp.arraySize; i++)
            {
                var e = listProp.GetArrayElementAtIndex(i);
                var key = e.FindPropertyRelative(nameof(BlendShapeTarget.rendererPath)).stringValue + "::"
                          + e.FindPropertyRelative(nameof(BlendShapeTarget.blendShapeName)).stringValue;
                if (!existing.ContainsKey(key)) existing[key] = e;
            }

            int added = 0, updated = 0, negative = 0;
            foreach (var r in renderers)
            {
                if (r?.Renderer == null) continue;
                var seen = new HashSet<string>();
                for (var i = 0; i < r.BlendShapeNames.Length; i++)
                {
                    var shape = r.BlendShapeNames[i];
                    if (!seen.Add(shape)) continue;

                    var value = r.Renderer.GetBlendShapeWeight(i);
                    if (Mathf.Abs(value) < 0.0001f) continue;
                    if (value < 0f) { negative++; continue; }
                    var weight = Mathf.Min(value, 100f);

                    if (existing.TryGetValue(r.Path + "::" + shape, out var element))
                    {
                        element.FindPropertyRelative(nameof(BlendShapeTarget.weight)).floatValue = weight;
                        updated++;
                        continue;
                    }

                    var index = listProp.arraySize;
                    listProp.arraySize++;
                    element = listProp.GetArrayElementAtIndex(index);
                    element.FindPropertyRelative(nameof(BlendShapeTarget.rendererPath)).stringValue = r.Path;
                    element.FindPropertyRelative(nameof(BlendShapeTarget.blendShapeName)).stringValue = shape;
                    element.FindPropertyRelative(nameof(BlendShapeTarget.weight)).floatValue = weight;
                    existing[r.Path + "::" + shape] = element;
                    added++;
                }
            }

            var message = added + updated == 0
                ? "0 以外の値になっているシェイプキーがありません"
                : $"追加 {added} / 更新 {updated}";
            if (negative > 0) message += $"（負の値 {negative} 件は除外）";
            Debug.Log($"[FaceTrackingAnimationEditor] 現在値から追加: {message}");
            EditorWindow.focusedWindow?.ShowNotification(new GUIContent(message));
        }
    }
}
