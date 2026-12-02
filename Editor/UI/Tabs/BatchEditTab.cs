using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Editing;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.UI.Tabs
{
    /// <summary>
    /// 既存 AnimationClip への一括編集タブ。プロファイルが無くても使える。
    /// </summary>
    internal sealed class BatchEditTab : IEditorTab
    {
        public string Title => L.TabBatchEdit;
        public int Order => 20;

        private readonly List<IClipOperation> _operations = new List<IClipOperation>();
        private FaceTrackingEditorContext _context;
        private Vector2 _clipScroll;
        private Vector2 _opScroll;
        private Vector2 _logScroll;
        private ClipOperationLog _lastLog;
        private bool _showLog;

        public void OnEnable(FaceTrackingEditorContext context)
        {
            _context = context;
        }

        public void OnGUI(FaceTrackingEditorContext context)
        {
            DrawClipList(context.BatchTargetClips);
            EditorGUILayout.Space(6);
            DrawOperations();
            EditorGUILayout.Space(6);
            DrawApply(context.BatchTargetClips);
            DrawLog();
        }

        // ---- 対象クリップ ---------------------------------------------------------

        private void DrawClipList(List<AnimationClip> clips)
        {
            clips.RemoveAll(c => c == null);

            EditorGUIHelper.Header($"{L.TargetClips} ({clips.Count})");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(L.AddFromSelection)) AddClips(clips, ClipCollectUtility.CollectFromSelection());
                if (GUILayout.Button(L.Clear, GUILayout.Width(60f))) clips.Clear();
            }

            var dropped = EditorGUIHelper.DropArea(L.DropHere, 32f);
            if (dropped != null) AddClips(clips, ClipCollectUtility.Collect(dropped));

            if (clips.Count == 0) return;

            _clipScroll = EditorGUILayout.BeginScrollView(_clipScroll, GUILayout.MaxHeight(140f));
            var removeIndex = -1;
            for (var i = 0; i < clips.Count; i++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    clips[i] = (AnimationClip)EditorGUILayout.ObjectField(clips[i], typeof(AnimationClip), false);
                    if (EditorGUIHelper.MiniButton("×")) removeIndex = i;
                }
            }
            EditorGUILayout.EndScrollView();

            if (removeIndex >= 0) clips.RemoveAt(removeIndex);
        }

        private static void AddClips(List<AnimationClip> clips, IEnumerable<AnimationClip> toAdd)
        {
            foreach (var clip in toAdd)
            {
                if (clip != null && !clips.Contains(clip)) clips.Add(clip);
            }
        }

        // ---- 操作 -----------------------------------------------------------------

        private void DrawOperations()
        {
            EditorGUIHelper.Header($"{L.Operations} ({_operations.Count})");

            if (GUILayout.Button(L.AddOperation))
            {
                ShowAddMenu();
            }

            if (_operations.Count == 0) return;

            _opScroll = EditorGUILayout.BeginScrollView(_opScroll);
            int moveFrom = -1, moveTo = -1, removeIndex = -1;

            for (var i = 0; i < _operations.Count; i++)
            {
                var op = _operations[i];
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label($"{i + 1}. {op.DisplayName}", EditorStyles.boldLabel);
                        GUILayout.FlexibleSpace();
                        using (new EditorGUI.DisabledScope(i == 0))
                        {
                            if (EditorGUIHelper.MiniButton("↑")) { moveFrom = i; moveTo = i - 1; }
                        }
                        using (new EditorGUI.DisabledScope(i == _operations.Count - 1))
                        {
                            if (EditorGUIHelper.MiniButton("↓")) { moveFrom = i; moveTo = i + 1; }
                        }
                        if (EditorGUIHelper.MiniButton("×")) removeIndex = i;
                    }

                    op.OnGUI();

                    var error = op.Validate();
                    if (error != null) EditorGUILayout.HelpBox(error, MessageType.Warning);
                }
            }
            EditorGUILayout.EndScrollView();

            if (moveFrom >= 0)
            {
                var op = _operations[moveFrom];
                _operations.RemoveAt(moveFrom);
                _operations.Insert(moveTo, op);
            }
            if (removeIndex >= 0) _operations.RemoveAt(removeIndex);
        }

        private void ShowAddMenu()
        {
            var menu = new GenericMenu();
            foreach (var entry in ClipOperationRegistry.Entries)
            {
                var captured = entry;
                menu.AddItem(new GUIContent(captured.DisplayName), false, () =>
                {
                    var op = ClipOperationRegistry.Create(captured);
                    if (op != null) _operations.Add(op);
                    _context?.Repaint?.Invoke();
                });
            }
            menu.ShowAsContext();
        }

        // ---- 実行 / ログ ------------------------------------------------------------

        private void DrawApply(List<AnimationClip> clips)
        {
            var hasError = _operations.Any(o => o.Validate() != null);
            using (new EditorGUI.DisabledScope(clips.Count == 0 || _operations.Count == 0 || hasError))
            {
                if (GUILayout.Button($"{L.ApplyOperations}（{clips.Count} クリップ × {_operations.Count} 操作）", GUILayout.Height(28f)))
                {
                    if (EditorUtility.DisplayDialog(L.ApplyOperations,
                            $"{clips.Count} 個のクリップを変更します。\n（Ctrl+Z で元に戻せます）", "実行", "キャンセル"))
                    {
                        _lastLog = BatchClipEditor.Apply(clips, _operations);
                        _showLog = true;
                        Debug.Log("[FaceTrackingAnimationEditor] " + _lastLog.ToDetailString());
                    }
                }
            }
        }

        private void DrawLog()
        {
            if (_lastLog == null) return;

            EditorGUILayout.HelpBox(_lastLog.Summary, MessageType.Info);
            _showLog = EditorGUILayout.Foldout(_showLog, $"ログ ({_lastLog.Lines.Count})", true);
            if (!_showLog) return;

            _logScroll = EditorGUILayout.BeginScrollView(_logScroll, GUILayout.MaxHeight(160f));
            foreach (var line in _lastLog.Lines.Take(500))
            {
                EditorGUILayout.LabelField(line, EditorStyles.miniLabel);
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
