using System.Collections.Generic;

namespace Syebun.FaceTrackingAnimationEditor.Generation
{
    /// <summary>
    /// 「これから作るクリップ」の設計図。アセットにはまだ書き込まれていない。
    /// 生成器（中身を決める）と書き込み（IO）を分離するための中間データ。
    /// </summary>
    public sealed class ClipBlueprint
    {
        public string ParameterName { get; }
        public ClipKind Kind { get; }
        public string Folder { get; }
        public string Name { get; }

        private readonly List<BlendShapeTarget> _keys = new List<BlendShapeTarget>();

        public ClipBlueprint(string parameterName, ClipKind kind, string folder, string name)
        {
            ParameterName = parameterName;
            Kind = kind;
            Folder = folder;
            Name = name;
        }

        public string AssetPath => Folder + "/" + Name + ".anim";

        /// <summary>キー（ブレンドシェイプ = 値）の一覧。値は BlendShapeTarget.weight に入る。</summary>
        public IReadOnlyList<BlendShapeTarget> Keys => _keys;

        /// <param name="overwrite">同じシェイプが既にある場合に値を上書きするか。</param>
        public void SetKey(string rendererPath, string blendShapeName, float value, bool overwrite = true)
        {
            var existing = _keys.Find(k => k.rendererPath == rendererPath && k.blendShapeName == blendShapeName);
            if (existing != null)
            {
                if (overwrite) existing.weight = value;
                return;
            }
            _keys.Add(new BlendShapeTarget(rendererPath, blendShapeName, value));
        }
    }
}
