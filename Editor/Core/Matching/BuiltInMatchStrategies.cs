using System;
using System.Text;

namespace Syebun.FaceTrackingAnimationEditor.Matching
{
    /// <summary>完全一致。</summary>
    public sealed class ExactMatchStrategy : IBlendShapeMatchStrategy
    {
        public int Priority => 0;

        public bool IsMatch(string candidate, string blendShapeName)
        {
            return string.Equals(candidate, blendShapeName, StringComparison.Ordinal);
        }
    }

    /// <summary>大文字小文字を無視して一致。</summary>
    public sealed class IgnoreCaseMatchStrategy : IBlendShapeMatchStrategy
    {
        public int Priority => 10;

        public bool IsMatch(string candidate, string blendShapeName)
        {
            return string.Equals(candidate, blendShapeName, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// 記号（_ - . 空白など）と大文字小文字を無視して一致。
    /// 例: "eyeBlink_L" と "EyeBlinkL"、"mouth.smile.left" と "MouthSmileLeft"
    /// </summary>
    public sealed class NormalizedMatchStrategy : IBlendShapeMatchStrategy
    {
        public int Priority => 20;

        public bool IsMatch(string candidate, string blendShapeName)
        {
            var a = Normalize(candidate);
            return a.Length > 0 && a == Normalize(blendShapeName);
        }

        public static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            var sb = new StringBuilder(value.Length);
            foreach (var c in value)
            {
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }
    }

    /// <summary>
    /// 末尾の左右表記 "Left"/"Right" と "L"/"R" を同一視して一致（記号・大小も無視）。
    /// 例: "EyeClosedLeft" ⇔ "EyeClosed_L"、"eyeBlinkLeft" ⇔ "eye_blink_L"
    /// </summary>
    public sealed class SideSuffixMatchStrategy : IBlendShapeMatchStrategy
    {
        public int Priority => 30;

        public bool IsMatch(string candidate, string blendShapeName)
        {
            var a = Canonicalize(candidate);
            return a.Length > 0 && a == Canonicalize(blendShapeName);
        }

        private static string Canonicalize(string value)
        {
            var n = NormalizedMatchStrategy.Normalize(value);
            if (n.EndsWith("left")) return n.Substring(0, n.Length - 4) + "l";
            if (n.EndsWith("right")) return n.Substring(0, n.Length - 5) + "r";
            return n;
        }
    }
}
