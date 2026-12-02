using System;
using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Syebun.FaceTrackingAnimationEditor.Templates
{
    /// <summary>モーションが動かす顔の部位。</summary>
    public enum FaceRegion
    {
        /// <summary>ブレンドシェイプを動かさない（状態管理・スムージングなど）。</summary>
        None = 0,
        Eye = 1,
        Mouth = 2,
        /// <summary>複数の部位を含む。</summary>
        Mixed = 3,
    }

    public sealed class FaceRegionSplitResult
    {
        public readonly Dictionary<FaceRegion, AnimatorController> Controllers = new Dictionary<FaceRegion, AnimatorController>();
        public readonly Dictionary<FaceRegion, int> MovedCounts = new Dictionary<FaceRegion, int>();
        public readonly List<string> Warnings = new List<string>();
        public bool HasAny => Controllers.Count > 0;
    }

    /// <summary>
    /// AnimatorController を「共通」「目周り」「口周り」に分ける。
    ///
    /// ・目周り / 口周りだけを動かす BlendTree / クリップを、Direct BlendTree から取り外して部位ごとの新しいコントローラーへ移す
    /// ・元のコントローラーには、ブレンドシェイプを動かさない部分（状態管理・表情無効化・スムージングなど）が「共通」として残る
    /// ・複数の部位が混在する Direct BlendTree は子単位で分ける（Direct の子は加算なので分けても結果は同じ）
    /// ・混在する 1D / 2D BlendTree は分けられないので共通側に残して警告
    /// ・取り外して空になった Direct BlendTree は共通側から消す
    /// ・Direct の重み（directBlendParameter）と階層は部位側でそのまま再現する
    /// ・別アセット（テンプレートの共有コントローラーなど）の BlendTree は書き換えず、共通側に複製してから書き換える
    ///
    /// 同じシェイプを別レイヤーで動かすと後ろのレイヤーで上書きされるため、判定は「重みのパラメータ」ではなく
    /// 「実際に動かすシェイプ」で行う。
    /// </summary>
    public sealed class FaceRegionControllerSplitter
    {
        /// <summary>取り出す部位（出力順）。</summary>
        public static readonly FaceRegion[] Regions = { FaceRegion.Eye, FaceRegion.Mouth };

        private readonly Func<AnimationClip, FaceRegion> _classifyClip;
        private readonly Dictionary<Motion, FaceRegion> _regionCache = new Dictionary<Motion, FaceRegion>();

        /// <summary>共通側で書き換えた BlendTree → 書き換え後（null は「空になったので削除」）。</summary>
        private readonly Dictionary<BlendTree, BlendTree> _rewritten = new Dictionary<BlendTree, BlendTree>();

        private readonly Dictionary<FaceRegion, Dictionary<BlendTree, BlendTree>> _cloneMaps = new Dictionary<FaceRegion, Dictionary<BlendTree, BlendTree>>();
        private readonly Dictionary<FaceRegion, HashSet<Motion>> _movedOriginals = new Dictionary<FaceRegion, HashSet<Motion>>();
        private readonly Dictionary<FaceRegion, AnimatorController> _targets = new Dictionary<FaceRegion, AnimatorController>();
        private AnimatorController _common;
        private FaceRegionSplitResult _result;

        public FaceRegionControllerSplitter(Func<AnimationClip, FaceRegion> classifyClip)
        {
            _classifyClip = classifyClip ?? throw new ArgumentNullException(nameof(classifyClip));
        }

        /// <summary>
        /// シェイプ名の接頭辞で部位を判定する分類器（目周りの接頭辞に一致 → 目、それ以外 → 口）。
        /// templateSourceOf でクリップをテンプレート側のクリップに戻してから判定する（アバター側の名前では判定できないため）。
        /// </summary>
        public static Func<AnimationClip, FaceRegion> PrefixClassifier(
            IReadOnlyCollection<string> eyePrefixes, Func<AnimationClip, AnimationClip> templateSourceOf = null)
        {
            var prefixes = eyePrefixes.Where(p => !string.IsNullOrEmpty(p)).ToArray();
            return clip =>
            {
                var source = templateSourceOf?.Invoke(clip) ?? clip;
                var region = FaceRegion.None;
                foreach (var binding in AnimationUtility.GetCurveBindings(source))
                {
                    var shape = BlendShapeBindingUtility.GetBlendShapeName(binding);
                    if (shape == null) continue;
                    var isEye = prefixes.Any(p => shape.StartsWith(p, StringComparison.OrdinalIgnoreCase));
                    region = Combine(region, isEye ? FaceRegion.Eye : FaceRegion.Mouth);
                }
                return region;
            };
        }

        public FaceRegion Classify(Motion motion)
        {
            if (motion == null) return FaceRegion.None;
            if (_regionCache.TryGetValue(motion, out var cached)) return cached;

            var region = FaceRegion.None;
            if (motion is AnimationClip clip)
            {
                region = _classifyClip(clip);
            }
            else if (motion is BlendTree tree)
            {
                foreach (var child in tree.children) region = Combine(region, Classify(child.motion));
            }

            _regionCache[motion] = region;
            return region;
        }

        /// <summary>
        /// 分割できるか。次のどちらかの Direct BlendTree をステートに持つ場合に true。
        /// ・目周りと口周りが混在している
        /// ・1 つの部位と、部位を動かさない部分（共通部分）が同居している
        /// 既に分割済みのコントローラー（目周りだけ / 口周りだけ / 共通部分だけ）は false。
        /// </summary>
        public bool CanSplit(AnimatorController controller)
        {
            foreach (var tree in EnumerateRootTrees(controller))
            {
                if (tree.blendType != BlendTreeType.Direct) continue;
                var region = Classify(tree);
                if (region == FaceRegion.Mixed) return true;
                if ((region == FaceRegion.Eye || region == FaceRegion.Mouth) && HasCommonContent(tree)) return true;
            }
            return false;
        }

        /// <summary>Direct BlendTree の中に、部位を動かさないモーション（共通部分）があるか。</summary>
        private bool HasCommonContent(BlendTree tree)
        {
            foreach (var child in tree.children)
            {
                if (child.motion == null) continue;
                var region = Classify(child.motion);
                if (region == FaceRegion.None) return true;
                // 混在している Direct の子は分割時に中まで分けるので中を調べる（単一部位の子は丸ごと移るので対象外）
                if (region == FaceRegion.Mixed && child.motion is BlendTree t
                    && t.blendType == BlendTreeType.Direct && HasCommonContent(t)) return true;
            }
            return false;
        }

        /// <summary>
        /// common（直接書き換えて共通側にする）から部位ごとの BlendTree を取り外し、outputPaths[部位] に部位側のコントローラーを作る。
        /// 既存の部位側コントローラーは中身を作り直す（GUID は維持）。取り出すものが無い部位のファイルは作らない（既存なら削除）。
        /// </summary>
        public FaceRegionSplitResult Split(AnimatorController common, IReadOnlyDictionary<FaceRegion, string> outputPaths)
        {
            _result = new FaceRegionSplitResult();
            if (!CanSplit(common)) return _result;

            _common = common;
            foreach (var region in Regions)
            {
                _targets[region] = PrepareController(outputPaths[region]);
                _cloneMaps[region] = new Dictionary<BlendTree, BlendTree>();
                _movedOriginals[region] = new HashSet<Motion>();
                _result.MovedCounts[region] = 0;
            }

            var collected = Regions.ToDictionary(r => r, r => new List<ChildMotion>());
            string rootName = null;

            foreach (var state in EnumerateStates(common))
            {
                if (!(state.motion is BlendTree tree)) continue;

                // 別ステートで既に書き換えた BlendTree を共有している場合は付け替えだけ
                if (_rewritten.TryGetValue(tree, out var rewrittenRoot))
                {
                    if (rewrittenRoot != tree)
                    {
                        state.motion = rewrittenRoot; // null = 中身がすべて部位側へ移った（編集用ステートなど）
                        EditorUtility.SetDirty(state);
                    }
                    continue;
                }

                var region = Classify(tree);
                if (region == FaceRegion.None) continue;
                if (tree.blendType != BlendTreeType.Direct)
                {
                    _result.Warnings.Add($"ステート '{state.name}' の {tree.name} は {tree.blendType} のため分割できません（共通側に残します）");
                    continue;
                }

                if (rootName != null)
                {
                    // 2 つ目以降のルート：部位の中身が既に移したものと同じなら外すだけ。別の内容なら分割しない
                    var pending = Regions.ToDictionary(r => r, r => new List<Motion>());
                    CollectRegionMotions(tree, pending, new HashSet<BlendTree>());
                    if (Regions.Any(r => pending[r].Any(m => !_movedOriginals[r].Contains(m))))
                    {
                        _result.Warnings.Add($"ステート '{state.name}' には最初のステートと異なる内容があるため、分割せず共通側に残します");
                        continue;
                    }
                }

                var moved = Regions.ToDictionary(r => r, r => new List<ChildMotion>());
                var newRoot = Extract(tree, moved, true);
                if (newRoot != tree)
                {
                    state.motion = newRoot;
                    EditorUtility.SetDirty(state);
                }

                // 2 つ目以降は同じ内容なので部位側には足さない（二重に効くため）
                if (rootName != null || Regions.All(r => moved[r].Count == 0)) continue;
                rootName = tree.name;
                foreach (var r in Regions) collected[r].AddRange(moved[r]);
            }

            foreach (var region in Regions)
            {
                var target = _targets[region];
                if (collected[region].Count == 0)
                {
                    AssetDatabase.DeleteAsset(outputPaths[region]);
                    continue;
                }

                var root = NewDirectTree(target, $"{rootName} ({region})", collected[region]);
                BuildLayers(target, $"Face_Tracking_{region}", $"FT {region}", root);
                RemoveUnreachableTrees(target);
                EditorUtility.SetDirty(target);
                _result.Controllers[region] = target;
            }

            RemoveDetachedOriginals(common);
            EditorUtility.SetDirty(common);
            return _result;
        }

        // ---- 取り外し ------------------------------------------------------------------

        /// <summary>
        /// tree から部位ごとの子を取り外し、部位側に複製した子を moved[部位] に追加する。
        /// 戻り値は共通側で使う BlendTree（別アセットなら共通側に複製したもの / 変更が無ければ tree / 空になったら null）。
        /// </summary>
        private BlendTree Extract(BlendTree tree, Dictionary<FaceRegion, List<ChildMotion>> moved, bool isRoot)
        {
            if (_rewritten.TryGetValue(tree, out var done)) return done;
            _rewritten[tree] = tree; // 循環参照ガード

            var keep = new List<ChildMotion>();
            var changed = false;

            foreach (var child in tree.children)
            {
                var region = Classify(child.motion);
                if (region == FaceRegion.Eye || region == FaceRegion.Mouth)
                {
                    _movedOriginals[region].Add(child.motion);
                    var copy = child;
                    copy.motion = CloneTo(region, child.motion);
                    moved[region].Add(copy);
                    _result.MovedCounts[region]++;
                    changed = true;
                    continue;
                }

                var kept = child;
                if (region == FaceRegion.Mixed && child.motion is BlendTree childTree)
                {
                    if (childTree.blendType == BlendTreeType.Direct)
                    {
                        var sub = Regions.ToDictionary(r => r, r => new List<ChildMotion>());
                        var newChild = Extract(childTree, sub, false);
                        foreach (var r in Regions)
                        {
                            if (sub[r].Count == 0) continue;
                            var wrapper = child;
                            wrapper.motion = NewDirectTree(_targets[r], $"{childTree.name} ({r})", sub[r]);
                            moved[r].Add(wrapper);
                        }

                        if (newChild == null)
                        {
                            changed = true; // 空になったので共通側から消す
                            continue;
                        }
                        if (newChild != childTree)
                        {
                            kept.motion = newChild;
                            changed = true;
                        }
                    }
                    else
                    {
                        _result.Warnings.Add($"{childTree.name} は複数の部位が混在する {childTree.blendType} のため分割できません（共通側に残します）");
                    }
                }

                keep.Add(kept);
            }

            if (!changed) return tree;

            if (keep.Count == 0 && !isRoot)
            {
                _rewritten[tree] = null;
                return null;
            }

            // 別アセット（テンプレートの共有コントローラーなど）の BlendTree は書き換えずに共通側へ複製する
            var target = AnimatorMotionUtility.IsOwnedBy(tree, _common) ? tree : AnimatorMotionUtility.CloneInto(tree, _common);
            target.children = keep.ToArray();
            EditorUtility.SetDirty(target);
            _rewritten[tree] = target;
            return target;
        }

        /// <summary>Extract が部位側へ移すモーションを、書き換えずに列挙する。</summary>
        private void CollectRegionMotions(BlendTree tree, Dictionary<FaceRegion, List<Motion>> result, HashSet<BlendTree> seen)
        {
            if (!seen.Add(tree)) return;
            foreach (var child in tree.children)
            {
                var region = Classify(child.motion);
                if (region == FaceRegion.Eye || region == FaceRegion.Mouth) result[region].Add(child.motion);
                else if (region == FaceRegion.Mixed && child.motion is BlendTree t && t.blendType == BlendTreeType.Direct)
                {
                    CollectRegionMotions(t, result, seen);
                }
            }
        }

        private Motion CloneTo(FaceRegion region, Motion motion)
        {
            if (!(motion is BlendTree tree)) return motion; // クリップは独立アセットなので共有でよい
            var map = _cloneMaps[region];
            if (map.TryGetValue(tree, out var existing)) return existing;

            var copy = AnimatorMotionUtility.CloneInto(tree, _targets[region]);
            map[tree] = copy;

            var children = copy.children;
            for (var i = 0; i < children.Length; i++) children[i].motion = CloneTo(region, children[i].motion);
            copy.children = children;
            return copy;
        }

        private static BlendTree NewDirectTree(AnimatorController owner, string name, List<ChildMotion> children)
        {
            var tree = new BlendTree
            {
                name = name,
                blendType = BlendTreeType.Direct,
                useAutomaticThresholds = false,
                hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(tree, owner);
            tree.children = children.ToArray();
            return tree;
        }

        // ---- 部位側コントローラー ------------------------------------------------------------

        private static AnimatorController PrepareController(string path)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);

            // 中身を作り直す（メインアセットは残すので GUID は維持）
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (sub != null && sub != controller) Object.DestroyImmediate(sub, true);
            }
            controller.layers = new AnimatorControllerLayer[0];
            controller.parameters = new AnimatorControllerParameter[0];
            return controller;
        }

        private void BuildLayers(AnimatorController target, string layerName, string stateName, BlendTree root)
        {
            // テンプレートに倣い、先頭は空のベースレイヤーにする
            target.AddLayer(target.name);
            target.AddLayer(layerName);
            var layers = target.layers;
            layers[1].defaultWeight = 1f;
            target.layers = layers;

            var state = target.layers[1].stateMachine.AddState(stateName);
            state.writeDefaultValues = true;
            state.motion = root;

            // 使うパラメータを共通側の定義からコピー
            var used = new HashSet<string>();
            CollectParameters(root, used);
            foreach (var name in used)
            {
                var original = _common.parameters.FirstOrDefault(p => p.name == name);
                target.AddParameter(original != null
                    ? new AnimatorControllerParameter
                    {
                        name = original.name,
                        type = original.type,
                        defaultFloat = original.defaultFloat,
                        defaultInt = original.defaultInt,
                        defaultBool = original.defaultBool,
                    }
                    : new AnimatorControllerParameter { name = name, type = AnimatorControllerParameterType.Float });
            }
        }

        private static void CollectParameters(Motion motion, HashSet<string> used)
        {
            if (!(motion is BlendTree tree)) return;
            if (tree.blendType == BlendTreeType.Direct)
            {
                foreach (var c in tree.children)
                {
                    if (!string.IsNullOrEmpty(c.directBlendParameter)) used.Add(c.directBlendParameter);
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(tree.blendParameter)) used.Add(tree.blendParameter);
                if (tree.blendType != BlendTreeType.Simple1D && !string.IsNullOrEmpty(tree.blendParameterY)) used.Add(tree.blendParameterY);
            }
            foreach (var c in tree.children) CollectParameters(c.motion, used);
        }

        // ---- 後片付け -------------------------------------------------------------------

        /// <summary>部位側へ移した / 空になって消した BlendTree のうち、共通側と同じファイルにあり参照されなくなったものを消す。</summary>
        private void RemoveDetachedOriginals(AnimatorController common)
        {
            var reachable = new HashSet<BlendTree>();
            foreach (var tree in EnumerateRootTrees(common)) CollectTrees(tree, reachable);

            var candidates = new HashSet<BlendTree>();
            foreach (var map in _cloneMaps.Values) candidates.UnionWith(map.Keys);
            candidates.UnionWith(_rewritten.Where(kv => kv.Value == null).Select(kv => kv.Key));

            // 共通側と同じファイルにあるものだけ消す（テンプレートの共有アセットには触れない）
            var ownerPath = AssetDatabase.GetAssetPath(common);
            foreach (var original in candidates)
            {
                if (original != null && !reachable.Contains(original) && AssetDatabase.GetAssetPath(original) == ownerPath)
                {
                    Object.DestroyImmediate(original, true);
                }
            }
        }

        /// <summary>部位側で使われなかった BlendTree（2 つ目以降のルートで作った重複など）を消す。</summary>
        private static void RemoveUnreachableTrees(AnimatorController controller)
        {
            var reachable = new HashSet<BlendTree>();
            foreach (var tree in EnumerateRootTrees(controller)) CollectTrees(tree, reachable);
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller)))
            {
                if (sub is BlendTree t && !reachable.Contains(t)) Object.DestroyImmediate(t, true);
            }
        }

        private static void CollectTrees(Motion motion, HashSet<BlendTree> set)
        {
            if (!(motion is BlendTree tree) || !set.Add(tree)) return;
            foreach (var c in tree.children) CollectTrees(c.motion, set);
        }

        // ---- 走査 ---------------------------------------------------------------------

        private static IEnumerable<AnimatorState> EnumerateStates(AnimatorController controller)
        {
            foreach (var layer in controller.layers)
            {
                if (layer.syncedLayerIndex >= 0) continue;
                foreach (var state in AnimatorMotionUtility.EnumerateStates(layer.stateMachine)) yield return state;
            }
        }

        private static IEnumerable<BlendTree> EnumerateRootTrees(AnimatorController controller)
        {
            var layers = controller.layers;
            foreach (var layer in layers)
            {
                if (layer.syncedLayerIndex >= 0 && layer.syncedLayerIndex < layers.Length)
                {
                    foreach (var state in AnimatorMotionUtility.EnumerateStates(layers[layer.syncedLayerIndex].stateMachine))
                    {
                        if (layer.GetOverrideMotion(state) is BlendTree o) yield return o;
                    }
                }
                else
                {
                    foreach (var state in AnimatorMotionUtility.EnumerateStates(layer.stateMachine))
                    {
                        if (state.motion is BlendTree t) yield return t;
                    }
                }
            }
        }

        private static FaceRegion Combine(FaceRegion a, FaceRegion b)
        {
            if (a == FaceRegion.None) return b;
            if (b == FaceRegion.None || a == b) return a;
            return FaceRegion.Mixed;
        }
    }
}
