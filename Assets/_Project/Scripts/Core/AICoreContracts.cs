namespace WindyHills.Core
{
    public enum AIAction
    {
        MoveLeft = 0,
        MoveRight = 1,
        Jump = 2,
        CastShadowBolt = 3,   // 1. Benzersiz Aksiyon: Menzilli Mermi
        PlaceSealTrap = 4,    // 2. Benzersiz Aksiyon: Zamanlı Alan Bombası
        TriggerShockwave = 5  // 3. Benzersiz Aksiyon: Yakın Menzil Şok Dalgası
    }

    public struct GameStateSnapshot
    {
        public float HorizontalDistance;
        public float VerticalDistance;
        public bool IsPlayerGrounded;
        public bool IsPlayerAttacking;
        public bool IsBoltReady;
        public bool IsTrapReady;
        public bool IsShockwaveReady;
    }

    public interface IAgentBrain
    {
        float CurrentEpsilon { get; }
        AIAction ChooseAction(GameStateSnapshot state);
        void Learn(GameStateSnapshot prevState, AIAction action, float reward, GameStateSnapshot nextState);
        void StartNewEpisode();
    }
}