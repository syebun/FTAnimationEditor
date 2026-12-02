using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Editing
{
    /// <summary>
    /// 一括編集操作の基底。フィルタに一致するブレンドシェイプバインディングごとに
    /// <see cref="ApplyToBinding"/> が呼ばれるので、それを実装するだけでよい。
    /// 全体を自分で処理したい場合は <see cref="Apply"/> をオーバーライドする。
    /// </summary>
    [Serializable]
    public abstract class ClipOperationBase : IClipOperation
    {
        public BlendShapeBindingFilter filter = new BlendShapeBindingFilter();

        public abstract string DisplayName { get; }
        public virtual int Order => 100;

        /// <summary>フィルタ UI を表示するか。</summary>
        protected virtual bool UseFilter => true;

        public void OnGUI()
        {
            if (UseFilter)
            {
                EditorGUILayout.LabelField("対象", EditorStyles.miniBoldLabel);
                using (new EditorGUI.IndentLevelScope())
                {
                    filter.OnGUI();
                }
                EditorGUILayout.LabelField("設定", EditorStyles.miniBoldLabel);
            }

            using (new EditorGUI.IndentLevelScope(UseFilter ? 1 : 0))
            {
                OnSettingsGUI();
            }
        }

        /// <summary>操作固有の設定 UI。</summary>
        protected abstract void OnSettingsGUI();

        public virtual string Validate() => null;

        public virtual bool Apply(AnimationClip clip, ClipOperationLog log)
        {
            var changed = false;
            // 途中でバインディングを書き換えるので先に配列化しておく
            var bindings = AnimationUtility.GetCurveBindings(clip).Where(b => !UseFilter || filter.IsMatch(b)).ToArray();
            foreach (var binding in bindings)
            {
                changed |= ApplyToBinding(clip, binding, log);
            }
            return changed;
        }

        /// <summary>1 バインディングへの処理。変更があれば true。</summary>
        protected abstract bool ApplyToBinding(AnimationClip clip, EditorCurveBinding binding, ClipOperationLog log);
    }
}
