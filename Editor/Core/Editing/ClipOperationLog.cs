using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Syebun.FaceTrackingAnimationEditor.Editing
{
    public sealed class ClipOperationLog
    {
        public readonly List<string> Lines = new List<string>();
        public int ProcessedClipCount;
        public int ChangedClipCount;

        public void Add(AnimationClip clip, string message)
        {
            Lines.Add(clip != null ? $"[{clip.name}] {message}" : message);
        }

        public string Summary => $"対象: {ProcessedClipCount} / 変更あり: {ChangedClipCount}";

        public string ToDetailString()
        {
            var sb = new StringBuilder(Summary).AppendLine();
            foreach (var line in Lines) sb.AppendLine(line);
            return sb.ToString();
        }
    }
}
