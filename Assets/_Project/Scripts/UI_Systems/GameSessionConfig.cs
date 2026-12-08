namespace WindyHills.Systems
{
    public enum AITrainingMode
    {
        Untrained,
        Pretrained
    }

    public static class GameSessionConfig
    {
        public static AITrainingMode SelectedMode { get; set; } = AITrainingMode.Untrained;
    }
}