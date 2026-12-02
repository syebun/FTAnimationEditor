using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Editing
{
    /// <summary>
    /// 既存クリップへの一括編集操作 1 つ分。
    /// 実装クラス（public・引数なしコンストラクタ）を追加すると「一括編集」タブの「操作を追加」メニューに自動で並ぶ。
    /// 通常は <see cref="ClipOperationBase"/> を継承すると楽。
    /// </summary>
    public interface IClipOperation
    {
        /// <summary>メニュー・見出しに表示する名前。"カテゴリ/名前" にするとサブメニューになる。</summary>
        string DisplayName { get; }

        /// <summary>メニューの並び順。</summary>
        int Order { get; }

        /// <summary>操作の設定 UI を描画する。</summary>
        void OnGUI();

        /// <summary>設定が不正ならエラーメッセージを返す（null なら OK）。</summary>
        string Validate();

        /// <summary>clip に操作を適用する。変更があれば true。</summary>
        bool Apply(AnimationClip clip, ClipOperationLog log);
    }
}
