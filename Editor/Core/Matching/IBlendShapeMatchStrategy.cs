namespace Syebun.FaceTrackingAnimationEditor.Matching
{
    /// <summary>
    /// 候補名とアバターのブレンドシェイプ名が一致するかを判定する戦略。
    /// 実装クラスを追加すると <see cref="BlendShapeAutoMatcher"/> に自動で組み込まれる。
    /// 候補名ごとに Priority の小さいものから順に試し、最初に見つかったものを採用する（候補名の順番が最優先）。
    /// </summary>
    public interface IBlendShapeMatchStrategy
    {
        int Priority { get; }

        bool IsMatch(string candidate, string blendShapeName);
    }
}
