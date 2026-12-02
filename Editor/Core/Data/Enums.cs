namespace Syebun.FaceTrackingAnimationEditor
{
    /// <summary>
    /// フェイストラッキングパラメータの値域。
    /// </summary>
    public enum ParameterRangeType
    {
        /// <summary>0 〜 1。1 本のクリップ（＋ニュートラル）で表現する。</summary>
        Unidirectional = 0,

        /// <summary>-1 〜 1。負側・正側で別のシェイプを動かす（例: JawX = JawLeft / JawRight）。</summary>
        Bidirectional = 1,
    }

    /// <summary>
    /// 1 パラメータから生成されるクリップの種類。
    /// </summary>
    public enum ClipKind
    {
        /// <summary>正側（値 = 1）。</summary>
        Positive = 0,

        /// <summary>負側（値 = -1）。Bidirectional のみ。</summary>
        Negative = 1,

        /// <summary>ニュートラル（値 = 0）。対象シェイプをすべて 0 にする。</summary>
        Neutral = 2,
    }
}
