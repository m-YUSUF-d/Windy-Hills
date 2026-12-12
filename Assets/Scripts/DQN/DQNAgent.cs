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
        int stateSize = 10,
        int actionCount = 7,
        int hiddenSize = 64,
        int memoryCapacity = 10000,
        int batchSize = 32,
        float learningRate = 0.001f,
        float gamma = 0.99f,
        float initialEpsilon = 1f,
        float minEpsilon = 0.05f,
        float epsilonDecay = 0.995f,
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

    public int SelectAction(float[] state)
    {
        if (state == null || state.Length != stateSize)
            return -1;

        if (UnityEngine.Random.value < epsilon)
            return UnityEngine.Random.Range(0, actionCount);

        float[] qValues = policyNetwork.Predict(state);

        int bestAction = 0;

        for (int i = 1; i < qValues.Length; i++)
        {
            if (qValues[i] > qValues[bestAction])
                bestAction = i;
        }

        return bestAction;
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

        foreach (Experience experience in batch)
        {
            float[] currentQ =
                policyNetwork.Predict(experience.State);

            float[] targetQ = (float[])currentQ.Clone();

            float targetValue = experience.Reward;

            if (!experience.Done)
            {
                float[] nextQ =
                    targetNetwork.Predict(experience.NextState);

                float maxNextQ = nextQ[0];

                for (int i = 1; i < nextQ.Length; i++)
                    maxNextQ = Mathf.Max(maxNextQ, nextQ[i]);

                targetValue += gamma * maxNextQ;
            }

            targetQ[experience.Action] = targetValue;

            policyNetwork.Train(
                experience.State,
                targetQ,
                learningRate
            );
        }

        trainingSteps++;

        if (trainingSteps % targetUpdateFrequency == 0)
            targetNetwork.CopyFrom(policyNetwork);

        epsilon = Mathf.Max(
            minEpsilon,
            epsilon * epsilonDecay
        );

        return true;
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
        epsilon = Mathf.Clamp(value, minEpsilon, 1f);
    }
}