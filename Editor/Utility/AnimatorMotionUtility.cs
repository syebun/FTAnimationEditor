using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Utility
{
    /// <summary>
    /// AnimatorController 内のモーション（ステート / BlendTree の子 / 同期レイヤーのオーバーライド）を走査・置換する。
    ///
    /// BlendTree が別アセット（テンプレートの共有コントローラーなど）にある場合は直接書き換えず、
    /// controller 内に複製してから書き換える（コピーオンライト）。テンプレート本体を壊さないため。
    /// </summary>
    public static class AnimatorMotionUtility
    {
        private sealed class Context
        {
            public AnimatorController Controller;
            public string OwnerPath;
            public IReadOnlyDictionary<Motion, Motion> Map;
            public readonly Dictionary<BlendTree, BlendTree> Done = new Dictionary<BlendTree, BlendTree>();
            public int Count;
        }

        /// <returns>置換した箇所の数</returns>
        public static int ReplaceMotions(AnimatorController controller, IReadOnlyDictionary<Motion, Motion> map)
        {
            var ctx = new Context { Controller = controller, OwnerPath = AssetDatabase.GetAssetPath(controller), Map = map };
            var layers = controller.layers;
            var layersChanged = false;

            for (var i = 0; i < layers.Length; i++)
            {
                var layer = layers[i];
                if (layer.syncedLayerIndex >= 0 && layer.syncedLayerIndex < layers.Length)
                {
                    foreach (var state in EnumerateStates(layers[layer.syncedLayerIndex].stateMachine))
                    {
                        var original = layer.GetOverrideMotion(state);
                        if (original == null) continue;
                        var replaced = Replace(original, ctx);
                        if (replaced == original) continue;
                        layer.SetOverrideMotion(state, replaced);
                        layersChanged = true;
                    }
                    layers[i] = layer;
                }
                else if (layer.stateMachine != null)
                {
                    foreach (var state in EnumerateStates(layer.stateMachine))
                    {
                        var replaced = Replace(state.motion, ctx);
                        if (replaced == state.motion) continue;
                        state.motion = replaced;
                        EditorUtility.SetDirty(state);
                    }
                }
            }

            if (layersChanged) controller.layers = layers;
            EditorUtility.SetDirty(controller);
            return ctx.Count;
        }

        public static IEnumerable<AnimatorState> EnumerateStates(AnimatorStateMachine stateMachine)
        {
            if (stateMachine == null) yield break;
            foreach (var child in stateMachine.states) yield return child.state;
            foreach (var sub in stateMachine.stateMachines)
            {
                foreach (var state in EnumerateStates(sub.stateMachine)) yield return state;
            }
        }

        /// <summary>tree が controller と同じアセットにあるか。</summary>
        public static bool IsOwnedBy(BlendTree tree, AnimatorController controller)
        {
            return AssetDatabase.GetAssetPath(tree) == AssetDatabase.GetAssetPath(controller);
        }

        /// <summary>tree を asset のサブアセットとして複製する（子の参照はそのまま）。</summary>
        public static BlendTree CloneInto(BlendTree tree, Object asset)
        {
            var copy = new BlendTree();
            EditorUtility.CopySerialized(tree, copy);
            copy.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(copy, asset);
            return copy;
        }

        private static Motion Replace(Motion motion, Context ctx)
        {
            if (motion == null) return null;
            if (ctx.Map.TryGetValue(motion, out var mapped))
            {
                ctx.Count++;
                return mapped;
            }

            if (!(motion is BlendTree tree)) return motion;
            if (ctx.Done.TryGetValue(tree, out var done)) return done;
            ctx.Done[tree] = tree; // 循環参照ガード

            var children = tree.children;
            var changed = false;
            for (var i = 0; i < children.Length; i++)
            {
                var replaced = Replace(children[i].motion, ctx);
                if (replaced == children[i].motion) continue;
                children[i].motion = replaced;
                changed = true;
            }
            if (!changed) return tree;

            var target = AssetDatabase.GetAssetPath(tree) == ctx.OwnerPath ? tree : CloneInto(tree, ctx.Controller);
            target.children = children;
            EditorUtility.SetDirty(target);
            ctx.Done[tree] = target;
            return target;
        }
    }
}
