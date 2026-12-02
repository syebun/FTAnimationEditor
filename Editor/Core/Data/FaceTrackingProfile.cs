using System.Collections.Generic;
using Syebun.FaceTrackingAnimationEditor.Standards;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor
{
    /// <summary>
    /// アバター 1 体分の「パラメータ ⇔ ブレンドシェイプ」対応と生成設定をまとめたアセット。
    /// レンダラーはアバタールートからの相対パスで保持するため、シーン上のオブジェクトには依存しない。
    /// </summary>
    [CreateAssetMenu(menuName = "syebun/Face Tracking Animation Profile", fileName = "FaceTrackingProfile")]
    public class FaceTrackingProfile : ScriptableObject
    {
        [Tooltip("使用する規格の ID（IFaceTrackingStandard.Id）")]
        public string standardId = UnifiedBlendShapesStandard.StandardId;

        [Tooltip("クリップの出力先フォルダ（Assets/ から始まるパス）")]
        public string outputFolder = "Assets/FaceTrackingAnimations";

        public ClipNamingRule namingRule = new ClipNamingRule();

        public ClipGenerationSettings generationSettings = new ClipGenerationSettings();

        public TemplateSettings template = new TemplateSettings();

        public List<ParameterMapping> mappings = new List<ParameterMapping>();

        [Tooltip("デフォルト状態の設定（テンプレートのニュートラルクリップごと）")]
        public List<DefaultStateSetting> defaultStates = new List<DefaultStateSetting>();

        [Tooltip("自動マッチングの対象にする SkinnedMeshRenderer のパス（アバタールート基準）")]
        public List<string> matchingRendererPaths = new List<string>();

        /// <summary>
        /// 対象メッシュの初期設定が済んでいるか。未設定のプロファイルは、アバター指定時に全メッシュを選択した状態で始める。
        /// </summary>
        [HideInInspector]
        public bool matchingRenderersInitialized = false;

        /// <summary>そのレンダラーが自動マッチングの対象か。</summary>
        public bool IsMatchingTarget(string rendererPath)
        {
            return matchingRendererPaths.Contains(rendererPath);
        }

        public ParameterMapping FindMapping(string parameterName)
        {
            return mappings.Find(m => m != null && m.parameterName == parameterName);
        }

        public DefaultStateSetting FindDefaultState(string neutralClipName)
        {
            return defaultStates.Find(d => d != null && d.neutralClipName == neutralClipName);
        }

        /// <summary>定義に対応するマッピングを取得し、無ければ追加する。</summary>
        public ParameterMapping GetOrAddMapping(FaceTrackingParameterDefinition definition)
        {
            var mapping = FindMapping(definition.Name);
            if (mapping != null) return mapping;

            mapping = ParameterMapping.FromDefinition(definition);
            mappings.Add(mapping);
            return mapping;
        }
    }
}
