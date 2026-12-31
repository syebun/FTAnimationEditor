using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.UI
{
    internal static class EditorGUIHelper
    {
        /// <summary>
        /// 文字列の選択ポップアップ。options が空ならテキスト入力にフォールバックする。
        /// 現在値が options に無い場合は先頭に「⚠」付きで表示し、値を保持する。
        /// </summary>
        public static string StringPopup(string current, string[] options, params GUILayoutOption[] layout)
        {
            if (options == null || options.Length == 0)
            {
                return EditorGUILayout.TextField(current ?? "", layout);
            }

            var index = System.Array.IndexOf(options, current);
            if (index >= 0)
            {
                var selected = EditorGUILayout.Popup(index, options, layout);
                return options[selected];
            }

            var display = new string[options.Length + 1];
            display[0] = string.IsNullOrEmpty(current) ? L.None : $"{current}  {L.MissingMark}";
            System.Array.Copy(options, 0, display, 1, options.Length);

            var sel = EditorGUILayout.Popup(0, display, layout);
            return sel == 0 ? current : options[sel - 1];
        }

        /// <summary>SerializedProperty(string) 版。変更時のみ書き込む（Undo 対応）。</summary>
        public static void StringPopup(SerializedProperty property, string[] options, params GUILayoutOption[] layout)
        {
            var current = property.stringValue;
            var next = StringPopup(current, options, layout);
            if (next != current) property.stringValue = next;
        }

        /// <summary>ドラッグ＆ドロップ領域。ドロップされたオブジェクトを返す（無ければ null）。</summary>
        public static Object[] DropArea(string label, float height = 40f)
        {
            var rect = GUILayoutUtility.GetRect(0f, height, GUILayout.ExpandWidth(true));
            GUI.Box(rect, label, EditorStyles.helpBox);

            var evt = Event.current;
            if (!rect.Contains(evt.mousePosition)) return null;

            switch (evt.type)
            {
                case EventType.DragUpdated:
                    DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                    evt.Use();
                    break;
                case EventType.DragPerform:
                    DragAndDrop.AcceptDrag();
                    evt.Use();
                    return DragAndDrop.objectReferences;
            }

            return null;
        }

        public static bool MiniButton(string label, float width = 22f)
        {
            return GUILayout.Button(label, EditorStyles.miniButton, GUILayout.Width(width));
        }

        private static GUIStyle _leftMiniButton;

        /// <summary>左寄せの小さいボタン（選択ウィンドウを開く値の欄用）。</summary>
        public static GUIStyle LeftMiniButton =>
            _leftMiniButton ?? (_leftMiniButton = new GUIStyle(EditorStyles.miniButton) { alignment = TextAnchor.MiddleLeft });

        public static void Header(string label)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        }

        private static readonly Dictionary<Color, GUIStyle> ColoredLabelCache = new Dictionary<Color, GUIStyle>();

        public static GUIStyle ColoredMiniLabel(Color color)
        {
            if (!ColoredLabelCache.TryGetValue(color, out var style))
            {
                style = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = color } };
                ColoredLabelCache[color] = style;
            }
            return style;
        }
    }
}
