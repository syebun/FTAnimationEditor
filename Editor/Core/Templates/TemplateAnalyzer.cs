using System;
using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Utility;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Templates
{
    /// <summary>テンプレートが参照する AnimatorController 1 つ分の情報。</summary>
    public sealed class TemplateControllerInfo
    {
        public AnimatorController Controller;

        /// <summary>ブレンドシェイプを動かしている（＝置き換え対象の）クリップ。</summary>
        public readonly List<AnimationClip> BlendShapeClips = new List<AnimationClip>();

        public bool NeedsReplacement => BlendShapeClips.Count > 0;
    }

    /// <summary>テンプレート Prefab の解析結果。</summary>
    public sealed class TemplateAnalysis
    {
        public string PrefabPath;
        public GameObject Prefab;

        /// <summary>
        /// 出力構成の基準フォルダ（自動）。Prefab と置き換え対象のクリップ・コントローラーに共通する最も深いフォルダ。
        /// 共通フォルダが Assets・Packages 直下まで遡る場合は Prefab のあるフォルダ。
        /// </summary>
        public string RootFolder = "";
        public readonly List<TemplateControllerInfo> Controllers = new List<TemplateControllerInfo>();

        /// <summary>置き換え対象クリップ（コントローラー間で重複なし）。</summary>
        public readonly List<AnimationClip> BlendShapeClips = new List<AnimationClip>();

        /// <summary>
        /// テンプレートが「動かす」シェイプ名（どこかで 0 以外の値になるもの）。
        /// 常に 0 のシェイプ（F_Default のようなリセット用）は含めない。
        /// </summary>
        public readonly List<string> ShapeNames = new List<string>();

        /// <summary>シェイプ名 → テンプレート上のレンダラーパス。</summary>
        public readonly Dictionary<string, string> ShapePaths = new Dictionary<string, string>();

        public readonly List<string> Warnings = new List<string>();

        /// <summary>
        /// ニュートラルクリップ名 → 同じ BlendTree でそれを共有するクリップ名（名前順）。
        /// ニュートラルクリップ = ブレンドシェイプが全部 0 で、BlendTree の子として他のクリップと並んでいるもの
        /// （Eye_Closed_Neutral_Left → Eye_Closed_Left, Eye_Closed_Squint_Left, Eye_Open_Squint_Left, Eye_Wide_Left など）。
        /// </summary>
        public readonly SortedDictionary<string, List<string>> NeutralClips = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);

        public bool IsValid => Prefab != null;
    }

    public static class TemplateAnalyzer
    {
        /// <summary>Prefab アセット（通常 / バリアント）かどうか。</summary>
        public static bool IsPrefabAsset(GameObject go)
        {
            if (go == null || !EditorUtility.IsPersistent(go)) return false;
            var type = PrefabUtility.GetPrefabAssetType(go);
            return type == PrefabAssetType.Regular || type == PrefabAssetType.Variant;
        }

        public static TemplateAnalysis Analyze(GameObject prefab)
        {
            var path = prefab != null ? AssetDatabase.GetAssetPath(prefab) : "";
            return Analyze(path);
        }

        public static TemplateAnalysis Analyze(string prefabPath)
        {
            var analysis = new TemplateAnalysis { PrefabPath = prefabPath };
            analysis.Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (analysis.Prefab == null)
            {
                analysis.Warnings.Add($"テンプレート Prefab が見つかりません: {prefabPath}");
                return analysis;
            }

            // コントローラー参照の収集（コンポーネント型に依存しない）
            var controllers = new List<RuntimeAnimatorController>();
            SerializedReferenceUtility.Visit(analysis.Prefab, (component, p) =>
            {
                if (p.propertyType == SerializedPropertyType.ObjectReference
                    && p.objectReferenceValue is RuntimeAnimatorController rac
                    && !controllers.Contains(rac))
                {
                    controllers.Add(rac);
                }

                // MA Merge Animator の pathMode が Absolute 以外だとクリップのパス基準が変わる
                if (p.name == "pathMode" && p.propertyType == SerializedPropertyType.Enum
                    && p.enumValueIndex >= 0 && p.enumValueIndex < p.enumNames.Length
                    && p.enumNames[p.enumValueIndex] != "Absolute")
                {
                    analysis.Warnings.Add($"{component.name} の pathMode が {p.enumNames[p.enumValueIndex]} です。生成クリップはアバタールート基準のパスなので、Absolute を推奨します。");
                }
            });

            var seenClips = new HashSet<AnimationClip>();
            var movingShapes = new HashSet<string>();

            foreach (var rac in controllers)
            {
                if (!(rac is AnimatorController controller))
                {
                    analysis.Warnings.Add($"{rac.name} は AnimatorController ではないため対象外です（{rac.GetType().Name}）");
                    continue;
                }

                var info = new TemplateControllerInfo { Controller = controller };
                foreach (var clip in controller.animationClips.Distinct())
                {
                    if (clip == null || !HasBlendShapeBinding(clip)) continue;
                    info.BlendShapeClips.Add(clip);
                    if (!seenClips.Add(clip)) continue;

                    analysis.BlendShapeClips.Add(clip);
                    CollectShapes(clip, analysis, movingShapes);
                }
                analysis.Controllers.Add(info);
            }

            // 0 以外の値になるシェイプだけを「テンプレートのシェイプ」とする
            analysis.ShapeNames.RemoveAll(n => !movingShapes.Contains(n));

            CollectNeutralClips(analysis);

            var related = new List<string> { prefabPath };
            related.AddRange(analysis.BlendShapeClips.Select(AssetDatabase.GetAssetPath));
            related.AddRange(analysis.Controllers.Where(c => c.NeedsReplacement).Select(c => AssetDatabase.GetAssetPath(c.Controller)));
            analysis.RootFolder = ComputeRootFolder(prefabPath, related);
            return analysis;
        }

        /// <summary>関連アセット（Assets / Packages 配下）の共通フォルダ。Assets・Packages 直下まで遡る、または両方にまたがるなら Prefab のフォルダ。</summary>
        public static string ComputeRootFolder(string prefabPath, IEnumerable<string> assetPaths)
        {
            var prefabFolder = ParentFolder(prefabPath);
            List<string> common = null;
            foreach (var path in assetPaths)
            {
                if (string.IsNullOrEmpty(path)
                    || !(path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase))) continue;
                var segments = ParentFolder(path).Split('/').ToList();
                if (common == null) { common = segments; continue; }
                var n = 0;
                while (n < common.Count && n < segments.Count
                       && string.Equals(common[n], segments[n], StringComparison.OrdinalIgnoreCase)) n++;
                common.RemoveRange(n, common.Count - n);
            }

            if (common == null || common.Count <= 1) return prefabFolder;
            return string.Join("/", common);
        }

        private static string ParentFolder(string assetPath)
        {
            var p = (assetPath ?? "").Replace('\\', '/');
            var i = p.LastIndexOf('/');
            return i > 0 ? p.Substring(0, i) : "Assets";
        }

        private static void CollectNeutralClips(TemplateAnalysis analysis)
        {
            var zero = new HashSet<AnimationClip>(analysis.BlendShapeClips.Where(IsAllZero));
            var map = new Dictionary<string, SortedSet<string>>();
            var visited = new HashSet<BlendTree>();

            foreach (var info in analysis.Controllers)
            {
                foreach (var tree in EnumerateBlendTrees(info.Controller, visited))
                {
                    var children = tree.children;
                    foreach (var child in children)
                    {
                        if (!(child.motion is AnimationClip neutral) || !zero.Contains(neutral)) continue;

                        if (!map.TryGetValue(neutral.name, out var set)) map[neutral.name] = set = new SortedSet<string>(StringComparer.Ordinal);
                        foreach (var other in children)
                        {
                            if (other.motion == neutral) continue;
                            foreach (var clip in EnumerateClips(other.motion))
                            {
                                if (!zero.Contains(clip) && clip.name != neutral.name) set.Add(clip.name);
                            }
                        }
                    }
                }
            }

            foreach (var kv in map)
            {
                if (kv.Value.Count > 0) analysis.NeutralClips[kv.Key] = kv.Value.ToList();
            }
        }

        private static IEnumerable<BlendTree> EnumerateBlendTrees(AnimatorController controller, HashSet<BlendTree> visited)
        {
            var machines = new Stack<AnimatorStateMachine>();
            foreach (var layer in controller.layers)
            {
                if (layer.stateMachine != null) machines.Push(layer.stateMachine);
            }

            while (machines.Count > 0)
            {
                var machine = machines.Pop();
                foreach (var child in machine.stateMachines) machines.Push(child.stateMachine);
                foreach (var state in machine.states)
                {
                    var motions = new Stack<Motion>();
                    motions.Push(state.state.motion);
                    while (motions.Count > 0)
                    {
                        if (!(motions.Pop() is BlendTree tree) || !visited.Add(tree)) continue;
                        yield return tree;
                        foreach (var c in tree.children) motions.Push(c.motion);
                    }
                }
            }
        }

        private static IEnumerable<AnimationClip> EnumerateClips(Motion motion)
        {
            if (motion is AnimationClip clip)
            {
                yield return clip;
            }
            else if (motion is BlendTree tree)
            {
                foreach (var c in tree.children)
                {
                    foreach (var inner in EnumerateClips(c.motion)) yield return inner;
                }
            }
        }

        private static bool IsAllZero(AnimationClip clip)
        {
            var any = false;
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (!BlendShapeBindingUtility.IsBlendShape(binding)) continue;
                any = true;
                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                if (curve != null && curve.keys.Any(k => !Mathf.Approximately(k.value, 0f))) return false;
            }
            return any;
        }

        private static bool HasBlendShapeBinding(AnimationClip clip)
        {
            return AnimationUtility.GetCurveBindings(clip).Any(BlendShapeBindingUtility.IsBlendShape);
        }

        private static void CollectShapes(AnimationClip clip, TemplateAnalysis analysis, HashSet<string> movingShapes)
        {
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                var shape = BlendShapeBindingUtility.GetBlendShapeName(binding);
                if (shape == null) continue;

                if (!analysis.ShapePaths.ContainsKey(shape))
                {
                    analysis.ShapePaths[shape] = binding.path;
                    analysis.ShapeNames.Add(shape);
                }

                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                if (curve != null && curve.keys.Any(k => !Mathf.Approximately(k.value, 0f)))
                {
                    movingShapes.Add(shape);
                }
            }
        }
    }
}
