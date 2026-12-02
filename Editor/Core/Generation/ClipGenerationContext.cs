namespace Syebun.FaceTrackingAnimationEditor.Generation
{
    /// <summary>
    /// 生成器に渡す共通情報。必要に応じてプロパティを追加していく（アバタールートなど）。
    /// </summary>
    public sealed class ClipGenerationContext
    {
        public FaceTrackingProfile Profile { get; }

        public ClipNamingRule Naming => Profile.namingRule;
        public ClipGenerationSettings Settings => Profile.generationSettings;
        public string OutputFolder => Profile.outputFolder;

        public ClipGenerationContext(FaceTrackingProfile profile)
        {
            Profile = profile;
        }

        public ClipBlueprint CreateBlueprint(ParameterMapping mapping, ClipKind kind)
        {
            return new ClipBlueprint(
                mapping.parameterName,
                kind,
                Naming.GetFolder(OutputFolder, mapping),
                Naming.GetClipName(mapping, kind));
        }
    }
}
