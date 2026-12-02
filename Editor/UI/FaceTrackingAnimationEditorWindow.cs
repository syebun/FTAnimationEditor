using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Standards;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Syebun.FaceTrackingAnimationEditor.UI
{
    /// <summary>
    /// メインウィンドウ。共通ヘッダ（プロファイル・アバター）とタブの切り替えだけを担当し、
    /// 各機能は <see cref="IEditorTab"/> 実装に任せる。
    /// </summary>
    public sealed class FaceTrackingAnimationEditorWindow : EditorWindow
    {
        // ドメインリロード後も残すためにシリアライズ
        [SerializeField] private FaceTrackingProfile _profile;
        [SerializeField] private GameObject _avatarRoot;
        [SerializeField] private int _tabIndex;

        private FaceTrackingEditorContext _context;
        private List<IEditorTab> _tabs;
        private string[] _tabTitles;

        [MenuItem(L.MenuPath)]
        public static void Open()
        {
            var window = GetWindow<FaceTrackingAnimationEditorWindow>();
            window.titleContent = new GUIContent(L.WindowTitle);
            window.minSize = new Vector2(480f, 400f);
            window.Show();
        }

        private void OnEnable()
        {
            RestoreState();

            _context = new FaceTrackingEditorContext
            {
                Profile = _profile,
                AvatarRoot = _avatarRoot != null ? _avatarRoot.transform : null,
                Repaint = Repaint,
            };

            _tabs = TypeInstanceCollector.CreateInstances<IEditorTab>().OrderBy(t => t.Order).ToList();
            _tabTitles = _tabs.Select(t => t.Title).ToArray();
            foreach (var tab in _tabs) tab.OnEnable(_context);

            Undo.undoRedoPerformed += OnUndoRedo;
            EditorSceneManager.sceneOpened += OnSceneOpened;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            EditorSceneManager.sceneOpened -= OnSceneOpened;

            // 閉じるときにも今の値を保存する（空の値では上書きしない：シーン切り替えで一時的に
            // アバターが見えなくなっている場合に、保存済みの値を消さないため。明示的に外したときは変更時に保存済み）
            if (_profile != null) WindowStateStore.SaveProfile(_profile);
            if (_avatarRoot != null) WindowStateStore.SaveAvatar(_avatarRoot);
        }

        /// <summary>
        /// 閉じる前のプロファイル / アバタールートを復元する。
        /// ドメインリロード時はシリアライズされた値が残っているので、空のものだけ補う。
        /// </summary>
        private void RestoreState()
        {
            if (_profile == null) _profile = WindowStateStore.LoadProfile();
            if (_avatarRoot == null) _avatarRoot = WindowStateStore.LoadAvatar();
        }

        /// <summary>アバターのあるシーンが後から開かれた場合も復元する。</summary>
        private void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (_avatarRoot != null || _context == null || !WindowStateStore.HasSavedAvatar) return;
            var avatar = WindowStateStore.LoadAvatar();
            if (avatar == null) return;
            _avatarRoot = avatar;
            _context.AvatarRoot = avatar.transform;
            Repaint();
        }

        private void OnUndoRedo()
        {
            _context?.SerializedProfile?.Update();
            Repaint();
        }

        private void OnHierarchyChange()
        {
            _context?.InvalidateRendererCache();
            Repaint();
        }

        private void OnGUI()
        {
            DrawHeader();
            _context.EnsureMatchingSelection();

            if (_tabs.Count == 0) return;
            _tabIndex = Mathf.Clamp(_tabIndex, 0, _tabs.Count - 1);

            EditorGUILayout.Space(4);
            _tabIndex = GUILayout.Toolbar(_tabIndex, _tabTitles);
            EditorGUILayout.Space(4);

            _tabs[_tabIndex].OnGUI(_context);
        }

        private void DrawHeader()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var profile = (FaceTrackingProfile)EditorGUILayout.ObjectField(L.Profile, _context.Profile, typeof(FaceTrackingProfile), false);
                    if (GUILayout.Button(L.NewProfile, GUILayout.Width(70f)))
                    {
                        var created = CreateProfileAsset();
                        if (created != null) profile = created;
                    }
                    SetProfile(profile);
                }

                var avatar = (GameObject)EditorGUILayout.ObjectField(L.AvatarRoot, _avatarRoot, typeof(GameObject), true);
                if (avatar != _avatarRoot)
                {
                    _avatarRoot = avatar;
                    _context.AvatarRoot = avatar != null ? avatar.transform : null;
                    WindowStateStore.SaveAvatar(avatar);
                }
            }
        }

        private void SetProfile(FaceTrackingProfile profile)
        {
            if (profile == _context.Profile) return;
            _profile = profile;
            _context.Profile = profile;
            WindowStateStore.SaveProfile(profile);
        }

        private FaceTrackingProfile CreateProfileAsset()
        {
            var defaultName = _avatarRoot != null ? $"FTProfile_{_avatarRoot.name}" : "FaceTrackingProfile";
            var path = EditorUtility.SaveFilePanelInProject(L.NewProfile, defaultName, "asset", "");
            if (string.IsNullOrEmpty(path)) return null;

            var profile = CreateInstance<FaceTrackingProfile>();
            var standard = FaceTrackingStandardRegistry.All.FirstOrDefault();
            if (standard != null) profile.standardId = standard.Id;
            profile.template.prefab = TemplateSettings.LastUsedPrefab;
            if (_avatarRoot != null)
            {
                profile.outputFolder = $"Assets/FaceTrackingAnimations/{ClipNamingRule.Sanitize(_avatarRoot.name)}";
            }

            AssetDatabase.CreateAsset(profile, path);
            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(profile);
            return profile;
        }
    }
}
