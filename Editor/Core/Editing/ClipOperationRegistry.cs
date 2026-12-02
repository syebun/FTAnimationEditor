using System;
using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Utility;

namespace Syebun.FaceTrackingAnimationEditor.Editing
{
    /// <summary>
    /// <see cref="IClipOperation"/> の実装を自動収集する。
    /// </summary>
    public static class ClipOperationRegistry
    {
        public sealed class Entry
        {
            public Type Type;
            public string DisplayName;
            public int Order;
        }

        private static List<Entry> _entries;

        public static IReadOnlyList<Entry> Entries
        {
            get
            {
                if (_entries == null)
                {
                    _entries = new List<Entry>();
                    foreach (var type in TypeInstanceCollector.GetConcreteTypes<IClipOperation>())
                    {
                        var sample = TypeInstanceCollector.CreateInstance<IClipOperation>(type);
                        if (sample == null) continue;
                        _entries.Add(new Entry { Type = type, DisplayName = sample.DisplayName, Order = sample.Order });
                    }
                    _entries = _entries.OrderBy(e => e.Order).ThenBy(e => e.DisplayName).ToList();
                }
                return _entries;
            }
        }

        public static IClipOperation Create(Entry entry)
        {
            return TypeInstanceCollector.CreateInstance<IClipOperation>(entry.Type);
        }
    }
}
