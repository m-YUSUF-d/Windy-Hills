namespace WindyHills.Systems
{
    public enum AITrainingMode
    {
        Untrained,
        Pretrained,
        FastParallelTraining
    }

    public static class GameSessionConfig
    {
        public static AITrainingMode SelectedMode { get; set; } = AITrainingMode.Untrained;
        public static bool HasStartedFromMenu { get; set; } = false;
        public static int ParallelArenaCount { get; set; } = 0; // 0 = use scene Inspector value
        public static float TrainingTimeScale { get; set; } = 0f; // 0 = use scene Inspector value
    }
}
