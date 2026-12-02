using System.Collections.Generic;
using System.Linq;
using Syebun.FaceTrackingAnimationEditor.Utility;

namespace Syebun.FaceTrackingAnimationEditor.Standards
{
    /// <summary>
    /// <see cref="IFaceTrackingStandard"/> の実装を自動収集するレジストリ。
    /// </summary>
    public static class FaceTrackingStandardRegistry
    {
        private static List<IFaceTrackingStandard> _standards;

        public static IReadOnlyList<IFaceTrackingStandard> All
        {
            get
            {
                if (_standards == null)
                {
                    _standards = TypeInstanceCollector.CreateInstances<IFaceTrackingStandard>()
                        .OrderBy(s => s.Order)
                        .ThenBy(s => s.DisplayName)
                        .ToList();
                }
                return _standards;
            }
        }

        public static IFaceTrackingStandard Find(string id)
        {
            return All.FirstOrDefault(s => s.Id == id);
        }
    }
}
