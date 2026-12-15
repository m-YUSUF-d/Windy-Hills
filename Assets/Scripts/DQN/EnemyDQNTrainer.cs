using System;
using System.Collections;
using System.IO;
using UnityEngine;

public class EnemyDQNTrainer : MonoBehaviour
{
    private int episodeCount;

    [Header("References")]
    [SerializeField] private EnemyAIEnvironment environment;

    [Header("Decision Settings")]
    [SerializeField, Min(0.1f)]
    private float decisionInterval = 0.5f;

    [Header("Training Settings")]
    [SerializeField, Min(1)]
    private int trainStepsPerDecision = 1;

    [SerializeField, Min(1)]
    private int batchSize = 32;

    [SerializeField, Min(1)]
    private int memoryCapacity = 10000;

    [SerializeField, Min(1)]
    private int hiddenSize = 64;

    [SerializeField, Min(0.000001f)]
    private float learningRate = 0.001f;

    [SerializeField, Range(0f, 1f)]
    private float gamma = 0.99f;

    [Header("Exploration")]
    [SerializeField, Range(0f, 1f)]
    private float initialEpsilon = 1f;

    [SerializeField, Range(0f, 1f)]
    private float minEpsilon = 0.05f;

    [SerializeField, Range(0.0001f, 1f)]
    private float epsilonDecay = 0.995f;

    [Header("Target Network")]
    [SerializeField, Min(1)]
    private int targetUpdateFrequency = 100;

    private DQNAgent agent;

    private float[] previousState;
    private int previousAction;

    private float decisionTimer;
    private float episodeReward;

    private int completedEpisodes;
    private int enemyWins;
    private int enemyLosses;
    private bool hasPendingAction;
    private bool episodeFinished;
    private bool initialized;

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
            initialEpsilon: initialEpsilon,
            minEpsilon: minEpsilon,
            epsilonDecay: epsilonDecay,
            targetUpdateFrequency: targetUpdateFrequency
        );

        episodeCount = TrainingLogger.GetLastEpisodeNumber();
        LoadModel();
        environment.ResetRewardTracking();

        initialized = true;

        BeginEpisode();

        Debug.Log("Enemy DQN training started.");
    }

    private void Update()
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

        decisionTimer += Time.deltaTime;

        if (decisionTimer < decisionInterval)
            return;

        decisionTimer = 0f;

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

        if (hasPendingAction)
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

        int action = agent.SelectAction(state);

        if (action < 0)
            return;

        previousState = (float[])state.Clone();
        previousAction = action;
        hasPendingAction = true;

        EnemyAIAction selectedAction = (EnemyAIAction)action;

        Debug.Log(
            $"[DQN] Episode: {episodeCount} | " +
            $"Action ID: {action} | " +
            $"Action: {selectedAction} | " +
            $"Epsilon: {agent.Epsilon:F3} | " +
            $"Memory: {agent.MemoryCount}"
        );

        environment.ExecuteAction(selectedAction);
    }

    private void TrainAvailable()
    {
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

        hasPendingAction = false;
        episodeFinished = true;

        TrainingLogger.LogEpisode(
            episodeCount,
            episodeReward,
            agent.Epsilon,
            agent.MemoryCount
        );

        SaveModel();

        Debug.Log(
            $"Episode: {episodeCount} | " +
            $"Reward: {episodeReward:F2} | " +
            $"Memory: {agent.MemoryCount} | " +
            $"Epsilon: {agent.Epsilon:F3}"
        );
    }
    [ContextMenu("Save DQN Model")]

    public void CompleteCurrentEpisode()
    {
        if (!initialized || agent == null || environment == null)
            return;

        if (episodeFinished)
            return;

        // Ölümden kaynaklanan son ödülü ve terminal deneyimi kaydet.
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

        // Önceki episode'a ait geçici verileri temizle.
        episodeFinished = false;
        hasPendingAction = false;

        previousState = null;
        previousAction = 0;

        decisionTimer = 0f;

        // Yeni karakter sağlık değerlerinden ödül takibini başlat.
        environment.ResetRewardTracking();

        // Agent yeniden oluşturulmaz.
        // Replay Buffer, epsilon ve öğrenilmiş ağırlıklar korunur.
        BeginEpisode();

        Debug.Log(
            $"DQN: Episode {episodeCount} started. " +
            $"Memory: {agent.MemoryCount} | " +
            $"Epsilon: {agent.Epsilon:F3}"
        );
    }
    private void SaveModel()
    {
        if (agent == null)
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

            string json = JsonUtility.ToJson(data, true);
            Directory.CreateDirectory(ModelDirectory);
            File.WriteAllText(ModelPath, json);

            Debug.Log(
                "DQN model saved: " + ModelPath
            );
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
                    "Saved model architecture differs. Starting fresh."
                );

                return;
            }

            if (agent.ImportPolicyParameters(data.parameters))
            {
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
        SaveModel();
    }
}
