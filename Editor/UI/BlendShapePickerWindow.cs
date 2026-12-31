using System;
using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Matching;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.UI
{
    /// <summary>
    /// ターゲットのシェイプキーを検索して選ぶウィンドウ（複数選択可）。
    /// 選択は、検索やメッシュの切り替えをまたいで保持する。
    /// 開いている間もメインウィンドウを操作できるので、書き込む直前に対象の行が変わっていないかを確認する。
    /// </summary>
    internal sealed class BlendShapePickerWindow : EditorWindow
    {
        private const float RowHeight = 18f;
        private const float CheckWidth = 18f;

        private FaceTrackingEditorContext _context;
        private FaceTrackingProfile _profile;
        private string _listPath;
        private string _ownerName;
        private int _elementIndex; // -1 なら追加
        private string _originalPath;
        private string _originalShape;

        private string _rendererPath;
        private readonly List<ShapeKey> _selection = new List<ShapeKey>(); // 選んだ順
        private bool _selectionTouched;
        private int _anchor = -1; // Shift での範囲選択・↑↓キーの起点（シェイプ番号）
        private string _search = "";
        private SearchField _searchField;
        private Vector2 _scroll;
        private bool _scrollToSelected;
        private readonly List<int> _filtered = new List<int>();

        private readonly struct ShapeKey : IEquatable<ShapeKey>
        {
            public readonly string RendererPath;
            public readonly string Shape;

            public ShapeKey(string rendererPath, string shape)
            {
                RendererPath = rendererPath;
                Shape = shape;
            }

            public bool Equals(ShapeKey other) => RendererPath == other.RendererPath && Shape == other.Shape;
            public override bool Equals(object obj) => obj is ShapeKey other && Equals(other);
            public override int GetHashCode() => (RendererPath, Shape).GetHashCode();
        }

        /// <summary>リストの index 番目のターゲットを選び直す。複数選んだ場合、2 つ目以降はその直後に追加する。</summary>
        public static void OpenForReplace(FaceTrackingEditorContext context, SerializedProperty listProp, int index)
        {
            var element = listProp.GetArrayElementAtIndex(index);
            Open(context, listProp, index,
                element.FindPropertyRelative(nameof(BlendShapeTarget.rendererPath)).stringValue,
                element.FindPropertyRelative(nameof(BlendShapeTarget.blendShapeName)).stringValue);
        }

        /// <summary>選んだシェイプ（複数可）をリストの末尾に追加する。</summary>
        public static void OpenForAdd(FaceTrackingEditorContext context, SerializedProperty listProp)
        {
            var last = listProp.arraySize > 0 ? listProp.GetArrayElementAtIndex(listProp.arraySize - 1) : null;
            var path = last?.FindPropertyRelative(nameof(BlendShapeTarget.rendererPath)).stringValue;
            Open(context, listProp, -1, path, "");
        }

        private static void Open(FaceTrackingEditorContext context, SerializedProperty listProp, int index, string path, string shape)
        {
            var isNew = !HasOpenInstances<BlendShapePickerWindow>();
            var window = GetWindow<BlendShapePickerWindow>(true, L.PickShapeTitle, true);
            window.minSize = new Vector2(300f, 320f);
            if (isNew)
            {
                var mouse = GUIUtility.GUIToScreenPoint(Event.current != null ? Event.current.mousePosition : Vector2.zero);
                window.position = new Rect(mouse.x + 20f, Mathf.Max(40f, mouse.y - 120f), 380f, 480f);
            }
            window.Setup(context, listProp, index, path, shape);
        }

        private void Setup(FaceTrackingEditorContext context, SerializedProperty listProp, int index, string path, string shape)
        {
            _context = context;
            _profile = context.Profile;
            _listPath = listProp.propertyPath;
            _ownerName = GetOwnerName(listProp.serializedObject, _listPath);
            _elementIndex = index;
            _originalPath = path;
            _originalShape = shape;

            _rendererPath = context.FindRenderer(path) != null ? path : context.Renderers[0].Path;
            _selection.Clear();
            _selectionTouched = false;
            var renderer = context.FindRenderer(_rendererPath);
            _anchor = Array.IndexOf(renderer.BlendShapeNames, shape);
            if (path == _rendererPath && _anchor >= 0) _selection.Add(new ShapeKey(path, shape));
            else _anchor = -1;
            _search = "";
            _scrollToSelected = true;
            _searchField = new SearchField();
            _searchField.SetFocus();
            Repaint();
        }

        /// <summary>リストを持つ枠の名前（パラメータ名 / ニュートラルクリップ名）。行がずれていないかの確認にも使う。</summary>
        private static string GetOwnerName(SerializedObject so, string listPath)
        {
            var dot = listPath.LastIndexOf('.');
            if (dot < 0) return "";
            var parent = listPath.Substring(0, dot + 1);
            var name = so.FindProperty(parent + nameof(ParameterMapping.parameterName))
                       ?? so.FindProperty(parent + nameof(DefaultStateSetting.neutralClipName));
            return name != null ? name.stringValue : "";
        }

        private void OnGUI()
        {
            // スクリプトの再読み込み後や、プロファイル・アバターが外れたときは対象が分からないので閉じる
            if (_context == null || _profile == null || _context.Profile != _profile || _context.Renderers.Count == 0)
            {
                Close();
                return;
            }

            var renderer = _context.FindRenderer(_rendererPath) ?? _context.Renderers[0];
            _rendererPath = renderer.Path;
            UpdateFilter(renderer);
            HandleKeys(renderer);

            EditorGUILayout.LabelField(_ownerName, EditorStyles.boldLabel);
            DrawMeshPopup();
            _search = _searchField.OnGUI(_search) ?? "";
            DrawList(renderer);
            DrawFooter();
        }

        private void UpdateFilter(RendererBlendShapes renderer)
        {
            // Layout と Repaint で行数が変わらないよう、Layout のときだけ更新する
            if (Event.current.type != EventType.Layout) return;
            var terms = _search.Split(new[] { ' ', '　' }, StringSplitOptions.RemoveEmptyEntries);
            _filtered.Clear();
            for (var i = 0; i < renderer.BlendShapeNames.Length; i++)
            {
                var name = renderer.BlendShapeNames[i];
                if (terms.All(t => name.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0)) _filtered.Add(i);
            }
        }

        private void DrawMeshPopup()
        {
            var paths = _context.RendererPaths;
            var current = Array.IndexOf(paths, _rendererPath);
            // パスの / はポップアップでサブメニューになるため、見た目の似た文字に置き換える
            var next = EditorGUILayout.Popup(L.PickShapeMesh, current, paths.Select(p => p.Replace('/', '\u2215')).ToArray());
            if (next == current) return;
            _rendererPath = paths[next];
            _anchor = Array.FindIndex(_context.FindRenderer(_rendererPath).BlendShapeNames, n => IsSelected(n));
            _scroll = Vector2.zero;
            _scrollToSelected = true;
            GUIUtility.ExitGUI();
        }

        private void DrawList(RendererBlendShapes renderer)
        {
            var area = GUILayoutUtility.GetRect(0f, 100000f, 60f, 100000f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            GUI.Box(area, GUIContent.none, EditorStyles.helpBox);
            if (_filtered.Count == 0)
            {
                GUI.Label(area, L.PickShapeEmpty, EditorStyles.centeredGreyMiniLabel);
                return;
            }

            var content = new Rect(0f, 0f, area.width - 16f, _filtered.Count * RowHeight);
            if (_scrollToSelected && Event.current.type == EventType.Repaint)
            {
                _scrollToSelected = false;
                var row = _filtered.IndexOf(_anchor);
                if (row >= 0)
                {
                    var y = row * RowHeight;
                    if (y < _scroll.y || y + RowHeight > _scroll.y + area.height) _scroll.y = Mathf.Max(0f, y - area.height * 0.5f);
                }
                Repaint();
            }

            _scroll = GUI.BeginScrollView(area, _scroll, content);
            // 数百件あるので、見えている行だけ描く
            var first = Mathf.Max(0, Mathf.FloorToInt(_scroll.y / RowHeight));
            var last = Mathf.Min(_filtered.Count - 1, Mathf.CeilToInt((_scroll.y + area.height) / RowHeight));
            for (var i = first; i <= last; i++) DrawRow(renderer, _filtered[i], new Rect(0f, i * RowHeight, content.width, RowHeight));
            GUI.EndScrollView();
        }

        private void DrawRow(RendererBlendShapes renderer, int shapeIndex, Rect rect)
        {
            var name = renderer.BlendShapeNames[shapeIndex];
            var evt = Event.current;

            if (evt.type == EventType.Repaint)
            {
                var selected = IsSelected(name);
                if (selected) EditorGUI.DrawRect(rect, new Color(0.24f, 0.49f, 0.91f, 0.45f));
                EditorStyles.toggle.Draw(new Rect(rect.x + 4f, rect.y, CheckWidth, rect.height), GUIContent.none, false, false, selected, false);
                var nameRect = new Rect(rect.x + 4f + CheckWidth, rect.y, rect.width - CheckWidth - 58f, rect.height);
                EditorStyles.label.Draw(nameRect, new GUIContent(name), false, false, false, false);

                // 現在 0 以外のシェイプは、どれが動いているか分かるように値を出す
                var mesh = renderer.Renderer != null ? renderer.Renderer.sharedMesh : null;
                var value = mesh != null && shapeIndex < mesh.blendShapeCount ? renderer.Renderer.GetBlendShapeWeight(shapeIndex) : 0f;
                if (Mathf.Abs(value) > 0.0001f)
                {
                    EditorStyles.miniLabel.Draw(new Rect(rect.xMax - 50f, rect.y, 46f, rect.height), new GUIContent(value.ToString("0.#")), false, false, false, false);
                }
            }
            else if (evt.type == EventType.MouseDown && evt.button == 0 && rect.Contains(evt.mousePosition))
            {
                var onCheck = evt.mousePosition.x < rect.x + 4f + CheckWidth;
                var decide = false;
                if (evt.shift) SelectRange(renderer, shapeIndex);
                else if (onCheck || EditorGUI.actionKey) Toggle(name);
                else
                {
                    SelectOnly(name);
                    decide = evt.clickCount == 2;
                }
                _anchor = shapeIndex;
                evt.Use();
                Repaint();
                if (decide) Decide();
            }
        }

        private void DrawFooter()
        {
            EditorGUILayout.LabelField(L.PickShapeHint, EditorStyles.centeredGreyMiniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                var names = string.Join(", ", _selection.Select(s => s.Shape));
                EditorGUILayout.LabelField(new GUIContent($"{_selection.Count} 件選択", names), EditorStyles.miniLabel, GUILayout.MinWidth(40f));
                using (new EditorGUI.DisabledScope(_selection.Count == 0))
                {
                    if (GUILayout.Button(L.DeselectAll, GUILayout.Width(70f)))
                    {
                        _selection.Clear();
                        _selectionTouched = true;
                    }
                }
                if (GUILayout.Button(L.PickShapeCancel, GUILayout.Width(80f)))
                {
                    Close();
                    GUIUtility.ExitGUI();
                }
                using (new EditorGUI.DisabledScope(_selection.Count == 0))
                {
                    if (GUILayout.Button(L.PickShapeOk, GUILayout.Width(80f))) Decide();
                }
            }
            EditorGUILayout.Space(2f);
        }

        // ---- 選択 ------------------------------------------------------------------

        private bool IsSelected(string shape)
        {
            return _selection.Contains(new ShapeKey(_rendererPath, shape));
        }

        private void SelectOnly(string shape)
        {
            _selection.Clear();
            _selection.Add(new ShapeKey(_rendererPath, shape));
            _selectionTouched = true;
        }

        private void Toggle(string shape)
        {
            var key = new ShapeKey(_rendererPath, shape);
            if (!_selection.Remove(key)) _selection.Add(key);
            _selectionTouched = true;
        }

        /// <summary>起点から shapeIndex までの、表示中の行を選択に加える。</summary>
        private void SelectRange(RendererBlendShapes renderer, int shapeIndex)
        {
            var to = _filtered.IndexOf(shapeIndex);
            var from = _filtered.IndexOf(_anchor);
            if (from < 0) from = to;
            for (var i = Mathf.Min(from, to); i <= Mathf.Max(from, to); i++)
            {
                var name = renderer.BlendShapeNames[_filtered[i]];
                if (!IsSelected(name)) _selection.Add(new ShapeKey(_rendererPath, name));
            }
            _selectionTouched = true;
        }

        private void HandleKeys(RendererBlendShapes renderer)
        {
            var evt = Event.current;
            if (evt.type != EventType.KeyDown || !string.IsNullOrEmpty(Input.compositionString)) return; // 日本語入力の変換中は無視

            switch (evt.keyCode)
            {
                case KeyCode.UpArrow:
                case KeyCode.DownArrow:
                    if (_filtered.Count > 0)
                    {
                        var row = _filtered.IndexOf(_anchor);
                        row = row < 0 ? 0 : Mathf.Clamp(row + (evt.keyCode == KeyCode.DownArrow ? 1 : -1), 0, _filtered.Count - 1);
                        if (evt.shift) SelectRange(renderer, _filtered[row]);
                        else SelectOnly(renderer.BlendShapeNames[_filtered[row]]);
                        _anchor = _filtered[row];
                        _scrollToSelected = true;
                    }
                    evt.Use();
                    Repaint();
                    break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    evt.Use();
                    // まだ何も選んでいなければ、検索で 1 件に絞れているものを選ぶ
                    if (!_selectionTouched && _filtered.Count == 1) SelectOnly(renderer.BlendShapeNames[_filtered[0]]);
                    var initialHidden = !_selectionTouched && !_filtered.Any(i => IsSelected(renderer.BlendShapeNames[i]));
                    if (_selection.Count > 0 && !initialHidden) Decide();
                    break;
                case KeyCode.Escape:
                    evt.Use();
                    Close();
                    GUIUtility.ExitGUI();
                    break;
            }
        }

        // ---- 反映 ------------------------------------------------------------------

        private void Decide()
        {
            var applied = Apply(out var skipped);
            _context.Repaint?.Invoke();
            Close();
            if (!applied) EditorUtility.DisplayDialog(L.PickShapeTitle, L.PickShapeStale, "OK");
            else if (skipped > 0) focusedWindow?.ShowNotification(new GUIContent($"登録済みの {skipped} 件は追加しませんでした"));
            GUIUtility.ExitGUI();
        }

        /// <param name="skipped">既にリストにあるため書き込まなかった数</param>
        /// <returns>書き込めたら true。開いた後に対象の行が変わっていたら何もせず false</returns>
        private bool Apply(out int skipped)
        {
            skipped = 0;
            var so = _context.SerializedProfile;
            so.Update();
            var list = so.FindProperty(_listPath);
            if (list == null || GetOwnerName(so, _listPath) != _ownerName) return false;

            var original = new ShapeKey(_originalPath, _originalShape);
            if (_elementIndex >= 0 && (_elementIndex >= list.arraySize || !ReadKey(list, _elementIndex).Equals(original))) return false;

            var keys = new List<ShapeKey>(_selection);
            var insertAt = list.arraySize;
            if (_elementIndex >= 0)
            {
                insertAt = _elementIndex + 1;
                // 元のシェイプも選ばれていればその行は残し、残りを直後に追加する
                if (!keys.Remove(original))
                {
                    var used = ReadKeys(list);
                    var first = keys.FindIndex(k => !used.Contains(k));
                    if (first >= 0)
                    {
                        WriteKey(list, _elementIndex, keys[first]);
                        keys.RemoveAt(first);
                    }
                }
            }

            var existing = ReadKeys(list);
            foreach (var key in keys)
            {
                if (!existing.Add(key))
                {
                    skipped++;
                    continue;
                }
                if (insertAt >= list.arraySize) list.arraySize++;
                else list.InsertArrayElementAtIndex(insertAt);
                WriteKey(list, insertAt, key);
                list.GetArrayElementAtIndex(insertAt).FindPropertyRelative(nameof(BlendShapeTarget.weight)).floatValue = 100f;
                insertAt++;
            }
            so.ApplyModifiedProperties();
            return true;
        }

        private static ShapeKey ReadKey(SerializedProperty list, int index)
        {
            var element = list.GetArrayElementAtIndex(index);
            return new ShapeKey(
                element.FindPropertyRelative(nameof(BlendShapeTarget.rendererPath)).stringValue,
                element.FindPropertyRelative(nameof(BlendShapeTarget.blendShapeName)).stringValue);
        }

        private static HashSet<ShapeKey> ReadKeys(SerializedProperty list)
        {
            var keys = new HashSet<ShapeKey>();
            for (var i = 0; i < list.arraySize; i++) keys.Add(ReadKey(list, i));
            return keys;
        }

        private static void WriteKey(SerializedProperty list, int index, ShapeKey key)
        {
            var element = list.GetArrayElementAtIndex(index);
            element.FindPropertyRelative(nameof(BlendShapeTarget.rendererPath)).stringValue = key.RendererPath;
            element.FindPropertyRelative(nameof(BlendShapeTarget.blendShapeName)).stringValue = key.Shape;
        }
    }
}
