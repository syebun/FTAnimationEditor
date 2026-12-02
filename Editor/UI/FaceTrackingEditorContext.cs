using System;
using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Matching;
using Syebun.FaceTrackingAnimationEditor.Standards;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.UI
{
    /// <summary>
    /// ウィンドウとタブで共有する状態。タブ同士は直接参照し合わず、ここを経由してやり取りする。
    /// </summary>
    public sealed class FaceTrackingEditorContext
    {
        private FaceTrackingProfile _profile;
        private SerializedObject _serializedProfile;
        private Transform _avatarRoot;
        private List<RendererBlendShapes> _renderers;
        private string[] _rendererPaths;

        public Action Repaint;

        /// <summary>一括編集タブの対象クリップ（生成タブから送り込める）。</summary>
        public readonly List<AnimationClip> BatchTargetClips = new List<AnimationClip>();

        public FaceTrackingProfile Profile
        {
            get => _profile;
            set
            {
                if (_profile == value) return;
                _profile = value;
                _serializedProfile = null;
            }
        }

        /// <summary>プロファイルの SerializedObject（Undo・Dirty が自動で扱える）。</summary>
        public SerializedObject SerializedProfile
        {
            get
            {
                if (_profile == null) return null;
                if (_serializedProfile == null || _serializedProfile.targetObject != _profile)
                {
                    _serializedProfile = new SerializedObject(_profile);
                }
                return _serializedProfile;
            }
        }

        public Transform AvatarRoot
        {
            get => _avatarRoot;
            set
            {
                if (_avatarRoot == value) return;
                _avatarRoot = value;
                InvalidateRendererCache();
            }
        }

        public IFaceTrackingStandard CurrentStandard =>
            _profile != null ? FaceTrackingStandardRegistry.Find(_profile.standardId) : null;

        public IReadOnlyList<RendererBlendShapes> Renderers
        {
            get
            {
                if (_renderers == null) _renderers = AvatarBlendShapeCollector.Collect(_avatarRoot);
                return _renderers;
            }
        }

        /// <summary>自動マッチングの対象レンダラー（プロファイルの「対象メッシュ」で絞り込み済み）。</summary>
        public IReadOnlyList<RendererBlendShapes> MatchingRenderers
        {
            get
            {
                if (_profile == null) return Renderers;
                return Renderers.Where(r => _profile.IsMatchingTarget(r.Path)).ToList();
            }
        }

        /// <summary>
        /// 対象メッシュが未設定のプロファイルを初期化する（選択が空なら全メッシュを選択）。
        /// 既に選択があるプロファイル（以前の「限定する」設定など）はそのまま使う。
        /// </summary>
        public void EnsureMatchingSelection()
        {
            if (_profile == null || _avatarRoot == null || _profile.matchingRenderersInitialized) return;

            RecordProfile("Initialize Matching Meshes");
            if (_profile.matchingRendererPaths.Count == 0)
            {
                _profile.matchingRendererPaths.AddRange(Renderers.Select(r => r.Path));
            }
            _profile.matchingRenderersInitialized = true;
            CommitProfile();
        }

        public string[] RendererPaths
        {
            get
            {
                if (_rendererPaths == null) _rendererPaths = Renderers.Select(r => r.Path).ToArray();
                return _rendererPaths;
            }
        }

        public RendererBlendShapes FindRenderer(string path)
        {
            return Renderers.FirstOrDefault(r => r.Path == path);
        }

        /// <summary>そのターゲットがアバター上に実在するか（アバター未指定なら null）。</summary>
        public bool? Exists(string rendererPath, string blendShapeName)
        {
            if (_avatarRoot == null) return null;
            var r = FindRenderer(rendererPath);
            return r != null && r.Contains(blendShapeName);
        }

        public void InvalidateRendererCache()
        {
            _renderers = null;
            _rendererPaths = null;
        }

        /// <summary>プロファイルを C# から直接書き換える前に呼ぶ。</summary>
        public void RecordProfile(string undoName)
        {
            if (_profile == null) return;
            Undo.RecordObject(_profile, undoName);
        }

        /// <summary>直接書き換えた後に呼ぶ（SerializedObject を最新化）。</summary>
        public void CommitProfile()
        {
            if (_profile == null) return;
            EditorUtility.SetDirty(_profile);
            _serializedProfile?.Update();
        }
    }
}
