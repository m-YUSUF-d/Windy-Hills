using System;
using System.Collections.Generic;
using UnityEngine;

public class DQNAgent
{
    private readonly QNetwork policyNetwork;
    private readonly QNetwork targetNetwork;
    private readonly ReplayBuffer replayBuffer;

    private readonly int stateSize;
    private readonly int actionCount;
    private readonly int batchSize;

    private readonly float gamma;
    private readonly float learningRate;
    private readonly float minEpsilon;
    private readonly float epsilonDecay;
    private readonly int targetUpdateFrequency;

    private float epsilon;
    private int trainingSteps;

    public int TrainingSteps => trainingSteps;
    public float Epsilon => epsilon;
    public int MemoryCount => replayBuffer.Count;

    public DQNAgent(
        int stateSize = 16,
        int actionCount = 7,
        int hiddenSize = 64,
        int memoryCapacity = 20000,
        int batchSize = 32,
        float learningRate = 0.001f,
        float gamma = 0.99f,
        float initialEpsilon = 1f,
        float minEpsilon = 0.05f,
        float epsilonDecay = 0.992f,
        int targetUpdateFrequency = 100)
    {
        if (stateSize <= 0 || actionCount <= 0 || hiddenSize <= 0)
            throw new ArgumentException("Network sizes must be positive.");

        this.stateSize = stateSize;
        this.actionCount = actionCount;
        this.batchSize = Mathf.Max(1, batchSize);

        this.learningRate = Mathf.Max(0.000001f, learningRate);
        this.gamma = Mathf.Clamp01(gamma);
        this.minEpsilon = Mathf.Clamp01(minEpsilon);
        this.epsilonDecay = Mathf.Clamp(epsilonDecay, 0.0001f, 1f);

        this.targetUpdateFrequency =
            Mathf.Max(1, targetUpdateFrequency);

        epsilon = Mathf.Clamp01(initialEpsilon);

        policyNetwork = new QNetwork(
            stateSize, hiddenSize, actionCount);

        targetNetwork = new QNetwork(
            stateSize, hiddenSize, actionCount);

        targetNetwork.CopyFrom(policyNetwork);

        replayBuffer = new ReplayBuffer(memoryCapacity);
    }

    public int SelectAction(float[] state, bool[] validActions = null, bool greedyOnly = false)
    {
        if (state == null || state.Length != stateSize)
            return -1;

        bool hasMask = validActions != null && validActions.Length == actionCount;

        if (!greedyOnly && UnityEngine.Random.value < epsilon)
        {
            if (!hasMask)
                return UnityEngine.Random.Range(0, actionCount);

            int validCount = 0;
            for (int i = 0; i < actionCount; i++)
                if (validActions[i]) validCount++;

            if (validCount == 0)
                return UnityEngine.Random.Range(0, actionCount);

            int pick = UnityEngine.Random.Range(0, validCount);
            for (int i = 0; i < actionCount; i++)
            {
                if (!validActions[i]) continue;
                if (pick == 0) return i;
                pick--;
            }
        }

        float[] qValues = policyNetwork.Predict(state);

        int bestAction = -1;
        float bestQ = float.NegativeInfinity;

        for (int i = 0; i < qValues.Length; i++)
        {
            if (hasMask && !validActions[i])
                continue;

            if (qValues[i] > bestQ)
            {
                bestQ = qValues[i];
                bestAction = i;
            }
        }

        return bestAction >= 0 ? bestAction : 0;
    }

    public void StoreExperience(
        float[] state,
        int action,
        float reward,
        float[] nextState,
        bool done)
    {
        if (state == null ||
            state.Length != stateSize ||
            action < 0 ||
            action >= actionCount)
            return;

        if (!done &&
            (nextState == null || nextState.Length != stateSize))
            return;

        replayBuffer.Add(new Experience(
            state,
            action,
            reward,
            nextState,
            done
        ));
    }

    public bool TrainStep()
    {
        List<Experience> batch =
            replayBuffer.Sample(batchSize);

        if (batch.Count == 0)
            return false;

        // Scale step size gently by batch size for stable mini-batch updates
        float scaledLr = learningRate / Mathf.Sqrt(batch.Count);

        foreach (Experience experience in batch)
        {
            float[] currentQ =
                policyNetwork.Predict(experience.State);

            float[] targetQ = (float[])currentQ.Clone();

            float targetValue = experience.Reward;

            if (!experience.Done)
            {
                // Double DQN: choose best next action with policyNetwork, evaluate with targetNetwork
                float[] nextPolicyQ =
                    policyNetwork.Predict(experience.NextState);

                int bestNextAction = 0;
                for (int i = 1; i < nextPolicyQ.Length; i++)
                {
                    if (nextPolicyQ[i] > nextPolicyQ[bestNextAction])
                        bestNextAction = i;
                }

                float[] nextTargetQ =
                    targetNetwork.Predict(experience.NextState);

                targetValue += gamma * nextTargetQ[bestNextAction];
            }

            targetQ[experience.Action] = targetValue;

            policyNetwork.Train(
                experience.State,
                targetQ,
                scaledLr
            );
        }

        trainingSteps++;

        if (trainingSteps % targetUpdateFrequency == 0)
            targetNetwork.CopyFrom(policyNetwork);

        return true;
    }

    // Called once per completed episode (not per training step!)
    public void DecayEpsilon()
    {
        epsilon = Mathf.Max(
            minEpsilon,
            epsilon * epsilonDecay
        );
    }

    public float[] ExportPolicyParameters()
    {
        return policyNetwork.ExportParameters();
    }

    public bool ImportPolicyParameters(float[] parameters)
    {
        if (!policyNetwork.ImportParameters(parameters))
            return false;

        targetNetwork.CopyFrom(policyNetwork);
        return true;
    }

    public void SetEpsilon(float value)
    {
        epsilon = Mathf.Clamp(value, 0f, 1f);
    }
}
