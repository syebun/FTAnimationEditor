using System.Collections.Generic;

namespace Syebun.FaceTrackingAnimationEditor.Standards
{
    /// <summary>
    /// Apple ARKit の 52 ブレンドシェイプ（Perfect Sync）規格。
    /// </summary>
    public sealed class ARKitStandard : FaceTrackingStandardBase
    {
        public const string StandardId = "ARKit52";

        public override string Id => StandardId;
        public override string DisplayName => "ARKit 52 (Perfect Sync)";
        public override int Order => 10;

        private static readonly string[] Names =
        {
            "eyeBlinkLeft", "eyeLookDownLeft", "eyeLookInLeft", "eyeLookOutLeft", "eyeLookUpLeft", "eyeSquintLeft", "eyeWideLeft",
            "eyeBlinkRight", "eyeLookDownRight", "eyeLookInRight", "eyeLookOutRight", "eyeLookUpRight", "eyeSquintRight", "eyeWideRight",
            "jawForward", "jawLeft", "jawRight", "jawOpen",
            "mouthClose", "mouthFunnel", "mouthPucker", "mouthLeft", "mouthRight",
            "mouthSmileLeft", "mouthSmileRight", "mouthFrownLeft", "mouthFrownRight",
            "mouthDimpleLeft", "mouthDimpleRight", "mouthStretchLeft", "mouthStretchRight",
            "mouthRollLower", "mouthRollUpper", "mouthShrugLower", "mouthShrugUpper",
            "mouthPressLeft", "mouthPressRight", "mouthLowerDownLeft", "mouthLowerDownRight",
            "mouthUpperUpLeft", "mouthUpperUpRight",
            "browDownLeft", "browDownRight", "browInnerUp", "browOuterUpLeft", "browOuterUpRight",
            "cheekPuff", "cheekSquintLeft", "cheekSquintRight",
            "noseSneerLeft", "noseSneerRight",
            "tongueOut",
        };

        protected override void Build(List<FaceTrackingParameterDefinition> list)
        {
            foreach (var name in Names)
            {
                list.Add(Uni(name, GetGroup(name)));
            }
        }

        private static string GetGroup(string name)
        {
            if (name.StartsWith("eye")) return "Eye";
            if (name.StartsWith("jaw")) return "Jaw";
            if (name.StartsWith("mouth")) return "Mouth";
            if (name.StartsWith("brow")) return "Brow";
            if (name.StartsWith("cheek")) return "Cheek";
            if (name.StartsWith("nose")) return "Nose";
            if (name.StartsWith("tongue")) return "Tongue";
            return "";
        }
    }
}
