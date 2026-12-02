using System.Collections.Generic;

namespace Syebun.FaceTrackingAnimationEditor.Standards
{
    /// <summary>
    /// VRCFaceTracking の Unified Blendshapes（ベースシェイプ）規格。
    /// https://docs.vrcft.io/docs/tutorial-avatars/tutorial-avatars-extras/unified-blendshapes
    ///
    /// ・パラメータ名 = UB のシェイプ名（PascalCase / 末尾 Right・Left）。自動マッチングは常にこの名前を最優先で探す。
    /// ・UB 名が見つからないアバター向けに、ARKit (Perfect Sync) 名を予備候補として持つ。
    ///   予備候補が不要なら各行の ARKit 引数を消すだけでよい。
    /// ・"_L" / "_R" などの表記ゆれは <see cref="Matching.SideSuffixMatchStrategy"/> が吸収する。
    /// ・合成シェイプ（Blended Shapes: EyeClosed, MouthSmile など）は左右を合算したものなので含めない。
    /// </summary>
    public sealed class UnifiedBlendShapesStandard : FaceTrackingStandardBase
    {
        public const string StandardId = "UnifiedBlendShapes";

        public override string Id => StandardId;
        public override string DisplayName => "Unified Blendshapes (VRCFT)";
        public override int Order => 0;

        protected override void Build(List<FaceTrackingParameterDefinition> list)
        {
            // ---- Eye (18) --------------------------------------------------------
            Sides(list, "Eye", "EyeLookOut", arkitSided: "eyeLookOut");
            Sides(list, "Eye", "EyeLookIn", arkitSided: "eyeLookIn");
            Sides(list, "Eye", "EyeLookUp", arkitSided: "eyeLookUp");
            Sides(list, "Eye", "EyeLookDown", arkitSided: "eyeLookDown");
            Sides(list, "Eye", "EyeClosed", arkitSided: "eyeBlink");
            Sides(list, "Eye", "EyeSquint", arkitSided: "eyeSquint");
            Sides(list, "Eye", "EyeWide", arkitSided: "eyeWide");
            Sides(list, "Eye", "EyeDilation");
            Sides(list, "Eye", "EyeConstrict");

            // ---- Brow (8) --------------------------------------------------------
            Sides(list, "Brow", "BrowPinch");
            Sides(list, "Brow", "BrowLowerer", arkitSided: "browDown");
            Sides(list, "Brow", "BrowInnerUp", arkitShared: "browInnerUp");
            Sides(list, "Brow", "BrowOuterUp", arkitSided: "browOuterUp");

            // ---- Nose (6) --------------------------------------------------------
            Sides(list, "Nose", "NoseSneer", arkitSided: "noseSneer");
            Sides(list, "Nose", "NasalDilation");
            Sides(list, "Nose", "NasalConstrict");

            // ---- Cheek (6) -------------------------------------------------------
            Sides(list, "Cheek", "CheekSquint", arkitSided: "cheekSquint");
            Sides(list, "Cheek", "CheekPuff", arkitShared: "cheekPuff");
            Sides(list, "Cheek", "CheekSuck");

            // ---- Jaw (8) ---------------------------------------------------------
            Single(list, "Jaw", "JawOpen", "jawOpen");
            Single(list, "Jaw", "MouthClosed", "mouthClose");
            Single(list, "Jaw", "JawRight", "jawRight");
            Single(list, "Jaw", "JawLeft", "jawLeft");
            Single(list, "Jaw", "JawForward", "jawForward");
            Single(list, "Jaw", "JawBackward");
            Single(list, "Jaw", "JawClench");
            Single(list, "Jaw", "JawMandibleRaise");

            // ---- Lip (14) --------------------------------------------------------
            Sides(list, "Lip", "LipSuckUpper", arkitShared: "mouthRollUpper");
            Sides(list, "Lip", "LipSuckLower", arkitShared: "mouthRollLower");
            Sides(list, "Lip", "LipSuckCorner");
            Sides(list, "Lip", "LipFunnelUpper", arkitShared: "mouthFunnel");
            Sides(list, "Lip", "LipFunnelLower", arkitShared: "mouthFunnel");
            Sides(list, "Lip", "LipPuckerUpper", arkitShared: "mouthPucker");
            Sides(list, "Lip", "LipPuckerLower", arkitShared: "mouthPucker");

            // ---- Mouth (26) ------------------------------------------------------
            Sides(list, "Mouth", "MouthUpperUp", arkitSided: "mouthUpperUp");
            Sides(list, "Mouth", "MouthLowerDown", arkitSided: "mouthLowerDown");
            Sides(list, "Mouth", "MouthUpperDeepen");
            Sides(list, "Mouth", "MouthUpper", arkitSided: "mouth");   // ≒ mouthRight / mouthLeft
            Sides(list, "Mouth", "MouthLower", arkitSided: "mouth");
            Sides(list, "Mouth", "MouthCornerPull", arkitSided: "mouthSmile");
            Sides(list, "Mouth", "MouthCornerSlant");
            Sides(list, "Mouth", "MouthFrown", arkitSided: "mouthFrown");
            Sides(list, "Mouth", "MouthStretch", arkitSided: "mouthStretch");
            Sides(list, "Mouth", "MouthDimple", arkitSided: "mouthDimple");
            Single(list, "Mouth", "MouthRaiserUpper", "mouthShrugUpper");
            Single(list, "Mouth", "MouthRaiserLower", "mouthShrugLower");
            Sides(list, "Mouth", "MouthPress", arkitSided: "mouthPress");
            Sides(list, "Mouth", "MouthTightener");

            // ---- Tongue (12) -----------------------------------------------------
            Single(list, "Tongue", "TongueOut", "tongueOut");
            Single(list, "Tongue", "TongueUp");
            Single(list, "Tongue", "TongueDown");
            Single(list, "Tongue", "TongueRight");
            Single(list, "Tongue", "TongueLeft");
            Single(list, "Tongue", "TongueRoll");
            Single(list, "Tongue", "TongueBendDown");
            Single(list, "Tongue", "TongueCurlUp");
            Single(list, "Tongue", "TongueSquish");
            Single(list, "Tongue", "TongueFlat");
            Single(list, "Tongue", "TongueTwistRight");
            Single(list, "Tongue", "TongueTwistLeft");

            // SoftPalateClose / ThroatSwallow / NeckFlexRight / NeckFlexLeft は
            // 「どのインターフェースでも未使用」（公式注記）のため含めない。
        }

        /// <summary>
        /// "{ubBase}Right" / "{ubBase}Left" を UB の並び順（Right → Left）で追加する。
        /// </summary>
        /// <param name="arkitSided">ARKit の左右付き名の基部（"eyeBlink" → eyeBlinkRight / eyeBlinkLeft）</param>
        /// <param name="arkitShared">左右共通の ARKit 名（"cheekPuff" など）</param>
        private static void Sides(
            List<FaceTrackingParameterDefinition> list,
            string group,
            string ubBase,
            string arkitSided = null,
            string arkitShared = null)
        {
            foreach (var side in new[] { "Right", "Left" })
            {
                var fallbacks = new List<string>();
                if (arkitSided != null) fallbacks.Add(arkitSided + side);
                if (arkitShared != null) fallbacks.Add(arkitShared);
                list.Add(Uni(ubBase + side, group, fallbacks.ToArray()));
            }
        }

        /// <summary>左右のない（または名前自体に左右を含む）シェイプを追加する。</summary>
        private static void Single(List<FaceTrackingParameterDefinition> list, string group, string ubName, params string[] arkitFallbacks)
        {
            list.Add(Uni(ubName, group, arkitFallbacks));
        }
    }
}
