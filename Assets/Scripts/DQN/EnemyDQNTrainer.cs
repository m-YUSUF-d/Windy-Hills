using System;
using System.Collections;
using System.IO;
using UnityEngine;
using WindyHills.Systems;

public class EnemyDQNTrainer : MonoBehaviour
{
    private int episodeCount;
    private int episodesSinceLastSave;

    [Header("References")]
    [SerializeField] private EnemyAIEnvironment environment;

    [Header("Mode & Performance")]
    [SerializeField] private bool isTrainingMode = true;
    [SerializeField] private bool verboseLogs = false;
    [SerializeField, Min(1)] private int saveEveryNEpisodes = 25;

    [Header("Decision Settings")]
    [SerializeField, Min(0.05f)]
    private float decisionInterval = 0.25f;

    [Header("Training Settings")]
    [SerializeField, Min(1)]
    private int trainStepsPerDecision = 1;

    [SerializeField, Min(1)]
    private int trainEveryNExperiences = 4;

    private int experiencesSinceLastTrain;

    [SerializeField, Min(1)]
    private int batchSize = 32;

    [SerializeField, Min(1)]
    private int memoryCapacity = 20000;

    [SerializeField, Min(1)]
    private int hiddenSize = 64;

    [SerializeField, Min(0.000001f)]
    private float learningRate = 0.001f;

    [SerializeField, Range(0f, 1f)]
    private float gamma = 0.99f;

    [Header("Exploration (Decayed Per Episode)")]
    [SerializeField, Range(0f, 1f)]
    private float initialEpsilon = 1f;

    [SerializeField, Range(0f, 1f)]
    private float minEpsilon = 0.05f;

    [SerializeField, Range(0.0001f, 1f)]
    private float epsilonDecay = 0.992f;

    [Header("Target Network")]
    [SerializeField, Min(1)]
    private int targetUpdateFrequency = 100;

    private DQNAgent agent;

    private float[] previousState;
    private int previousAction;

    private float decisionTimer;
    private float episodeReward;

    private bool hasPendingAction;
    private bool episodeFinished;
    private bool initialized;

    public bool IsReady => initialized && agent != null;
    public bool IsTrainingMode => isTrainingMode;
    public float DecisionInterval => decisionInterval;
    public float CurrentEpsilon => agent != null ? agent.Epsilon : 0f;
    public int MemoryCount => agent != null ? agent.MemoryCount : 0;
    public int TotalEpisodes => episodeCount;

    private string ModelDirectory =>
        Path.Combine(
            Directory.GetParent(Application.dataPath).FullName,
            "TrainingData",
            "Models"
        );

    private string ModelPath =>
        Path.Combine(ModelDirectory, "EnemyDQNModel.json");

    [Serializable]
    private class ModelData
    {
        public int stateSize;
        public int actionCount;
        public int hiddenSize;
        public float epsilon;
        public float[] parameters;
    }

    private IEnumerator Start()
    {
        // Wait until other components finish Start().
        yield return null;

        if (environment == null)
            TryGetComponent(out environment);

        if (environment == null)
        {
            Debug.LogError(
                "EnemyDQNTrainer: EnemyAIEnvironment not found."
            );

            enabled = false;
            yield break;
        }

        ApplySessionMode();

        int stateSize = EnemyAIState.ObservationSize;
        int actionCount = Enum.GetValues(
            typeof(EnemyAIAction)
        ).Length;

        agent = new DQNAgent(
            stateSize: stateSize,
            actionCount: actionCount,
            hiddenSize: hiddenSize,
            memoryCapacity: memoryCapacity,
            batchSize: batchSize,
            learningRate: learningRate,
            gamma: gamma,
            initialEpsilon: isTrainingMode ? initialEpsilon : 0f,
            minEpsilon: isTrainingMode ? minEpsilon : 0f,
            epsilonDecay: epsilonDecay,
            targetUpdateFrequency: targetUpdateFrequency
        );

        episodeCount = TrainingLogger.GetLastEpisodeNumber();

        if (GameSessionConfig.SelectedMode != AITrainingMode.Untrained)
        {
            LoadModel();
        }

        if (!isTrainingMode)
        {
            agent.SetEpsilon(0f);
        }

        environment.ResetRewardTracking();

        initialized = true;

        BeginEpisode();

        Debug.Log(
            $"Enemy DQN started. Mode: {GameSessionConfig.SelectedMode} | " +
            $"Training: {isTrainingMode} | StateSize: {stateSize} | Epsilon: {agent.Epsilon:F3}"
        );
    }

    private void ApplySessionMode()
    {
        switch (GameSessionConfig.SelectedMode)
        {
            case AITrainingMode.Pretrained:
                isTrainingMode = false;
                verboseLogs = false;
                break;

            case AITrainingMode.FastParallelTraining:
                isTrainingMode = true;
                verboseLogs = false;
                break;

            case AITrainingMode.Untrained:
            default:
                isTrainingMode = true;
                break;
        }
    }

    private void FixedUpdate()
    {
        if (!initialized || episodeFinished)
            return;

        if (environment.IsEpisodeDone)
        {
            FinishEpisode();
            return;
        }

        // Wait until the current attack finishes.
        if (environment.IsAttackBusy)
            return;

        decisionTimer += Time.fixedDeltaTime;

        if (decisionTimer < decisionInterval)
            return;

        decisionTimer -= decisionInterval;

        AdvanceDecision();
    }

    private void BeginEpisode()
    {
        episodeCount++;
        episodeReward = 0f;

        if (environment.IsEpisodeDone)
        {
            FinishEpisode();
            return;
        }

        float[] state = environment.GetObservation();
        ChooseAndExecute(state);
    }

    private void AdvanceDecision()
    {
        float[] nextState = environment.GetObservation();

        if (nextState == null)
        {
            FinishEpisode();
            return;
        }

        if (hasPendingAction && isTrainingMode)
        {
            float reward = environment.CollectReward();
            episodeReward += reward;

            agent.StoreExperience(
                previousState,
                previousAction,
                reward,
                nextState,
                false
            );

            TrainAvailable();
        }

        ChooseAndExecute(nextState);
    }

    private void ChooseAndExecute(float[] state)
    {
        if (state == null)
            return;

        bool[] validActions = environment.GetValidActions();
        int action = agent.SelectAction(state, validActions, greedyOnly: !isTrainingMode);

        if (action < 0)
            return;

        previousState = (float[])state.Clone();
        previousAction = action;
        hasPendingAction = true;

        EnemyAIAction selectedAction = (EnemyAIAction)action;

        if (verboseLogs)
        {
            Debug.Log(
                $"[DQN] Episode: {episodeCount} | " +
                $"Action: {selectedAction} | " +
                $"Epsilon: {agent.Epsilon:F3} | " +
                $"Memory: {agent.MemoryCount}"
            );
        }

        environment.ExecuteAction(selectedAction);
    }

    private void TrainAvailable()
    {
        if (!isTrainingMode)
            return;

        for (int i = 0; i < trainStepsPerDecision; i++)
        {
            if (!agent.TrainStep())
                break;
        }
    }

    private void FinishEpisode()
    {
        if (episodeFinished)
            return;

        if (isTrainingMode)
        {
            float finalReward = environment.CollectReward();
            episodeReward += finalReward;

            if (hasPendingAction)
            {
                agent.StoreExperience(
                    previousState,
                    previousAction,
                    finalReward,
                    null,
                    true
                );

                TrainAvailable();
            }

            agent.DecayEpsilon();

            TrainingLogger.LogEpisode(
                episodeCount,
                episodeReward,
                agent.Epsilon,
                agent.MemoryCount
            );

            episodesSinceLastSave++;
            if (episodesSinceLastSave >= saveEveryNEpisodes)
            {
                episodesSinceLastSave = 0;
                SaveModel();
            }
        }

        hasPendingAction = false;
        episodeFinished = true;

        if (verboseLogs)
        {
            Debug.Log(
                $"Episode: {episodeCount} | " +
                $"Reward: {episodeReward:F2} | " +
                $"Memory: {agent.MemoryCount} | " +
                $"Epsilon: {agent.Epsilon:F3}"
            );
        }
    }

    // =========================================
    // SHARED AGENT API FOR PARALLEL ARENAS
    // =========================================

    public int SelectActionForWorker(float[] state, bool[] validActions)
    {
        if (!IsReady || state == null)
            return -1;

        return agent.SelectAction(state, validActions, greedyOnly: !isTrainingMode);
    }

    public void StoreAndTrainFromWorker(
        float[] state,
        int action,
        float reward,
        float[] nextState,
        bool done)
    {
        if (!IsReady || !isTrainingMode)
            return;

        agent.StoreExperience(state, action, reward, nextState, done);
        experiencesSinceLastTrain++;

        if (experiencesSinceLastTrain >= trainEveryNExperiences)
        {
            experiencesSinceLastTrain = 0;
            TrainAvailable();
        }
    }

    public void NotifyWorkerEpisodeFinished(float totalReward)
    {
        if (!IsReady || !isTrainingMode)
            return;

        episodeCount++;
        agent.DecayEpsilon();

        TrainingLogger.LogEpisode(
            episodeCount,
            totalReward,
            agent.Epsilon,
            agent.MemoryCount
        );

        episodesSinceLastSave++;
        if (episodesSinceLastSave >= saveEveryNEpisodes)
        {
            episodesSinceLastSave = 0;
            SaveModel();
        }
    }

    public void SetVerboseLogs(bool enabled)
    {
        verboseLogs = enabled;
    }

    [ContextMenu("Save DQN Model")]
    public void SaveModelNow()
    {
        SaveModel();
    }

    public void ResetModelAndEpsilon()
    {
        int stateSize = EnemyAIState.ObservationSize;
        int actionCount = Enum.GetValues(typeof(EnemyAIAction)).Length;

        agent = new DQNAgent(
            stateSize: stateSize,
            actionCount: actionCount,
            hiddenSize: hiddenSize,
            memoryCapacity: memoryCapacity,
            batchSize: batchSize,
            learningRate: learningRate,
            gamma: gamma,
            initialEpsilon: initialEpsilon,
            minEpsilon: minEpsilon,
            epsilonDecay: epsilonDecay,
            targetUpdateFrequency: targetUpdateFrequency
        );

        experiencesSinceLastTrain = 0;
        hasPendingAction = false;
        previousState = null;
        decisionTimer = 0f;

        if (File.Exists(ModelPath))
            File.Delete(ModelPath);

        Debug.Log("[DQN] Model and ReplayBuffer reset! Epsilon restored to 1.0.");
    }

    public void CompleteCurrentEpisode()
    {
        if (!initialized || agent == null || environment == null)
            return;

        if (episodeFinished)
            return;

        FinishEpisode();
    }

    public void StartNextEpisode()
    {
        if (!initialized || agent == null || environment == null)
            return;

        if (!episodeFinished)
        {
            Debug.LogError(
                "EnemyDQNTrainer: Previous episode has not finished!"
            );

            return;
        }

        episodeFinished = false;
        hasPendingAction = false;

        previousState = null;
        previousAction = 0;

        decisionTimer = 0f;

        environment.ResetRewardTracking();

        BeginEpisode();
    }

    private void SaveModel()
    {
        if (agent == null || !isTrainingMode)
            return;

        try
        {
            ModelData data = new ModelData
            {
                stateSize = EnemyAIState.ObservationSize,

                actionCount = Enum.GetValues(
                    typeof(EnemyAIAction)
                ).Length,

                hiddenSize = hiddenSize,
                epsilon = agent.Epsilon,
                parameters = agent.ExportPolicyParameters()
            };

            string json = JsonUtility.ToJson(data, false);
            Directory.CreateDirectory(ModelDirectory);
            File.WriteAllText(ModelPath, json);

            if (verboseLogs)
                Debug.Log("DQN model saved: " + ModelPath);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "Could not save DQN model: " +
                exception.Message
            );
        }
    }

    private void LoadModel()
    {
        if (!File.Exists(ModelPath))
        {
            Debug.Log("No saved DQN model found. Starting fresh.");
            return;
        }

        try
        {
            string json = File.ReadAllText(ModelPath);

            ModelData data =
                JsonUtility.FromJson<ModelData>(json);

            if (data == null ||
                data.stateSize != EnemyAIState.ObservationSize ||
                data.actionCount != Enum.GetValues(
                    typeof(EnemyAIAction)
                ).Length ||
                data.hiddenSize != hiddenSize)
            {
                Debug.LogWarning(
                    "Saved model architecture differs (expected stateSize " +
                    EnemyAIState.ObservationSize + "). Starting fresh."
                );

                return;
            }

            if (agent.ImportPolicyParameters(data.parameters))
            {
                if (isTrainingMode)
                    agent.SetEpsilon(data.epsilon);

                Debug.Log("Saved DQN model loaded.");
            }
            else
            {
                Debug.LogWarning(
                    "Saved DQN parameters are invalid. Starting fresh."
                );
            }
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "Could not load DQN model: " +
                exception.Message
            );
        }
    }

    private void OnApplicationQuit()
    {
        if (isTrainingMode)
            SaveModel();
    }
}
