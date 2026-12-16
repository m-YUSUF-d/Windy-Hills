using System;
using UnityEngine;

public class QNetwork
{
    private readonly int[] layers;

    // weights[layer][neuron][input]
    private readonly float[][][] weights;
    private readonly float[][] biases;

    private const float GradientClip = 1f;

    public QNetwork(int inputSize, int hiddenSize, int outputSize)
    {
        layers = new int[]
        {
            inputSize,
            hiddenSize,
            hiddenSize,
            outputSize
        };

        weights = new float[layers.Length - 1][][];
        biases = new float[layers.Length - 1][];

        Initialize();
    }

    private void Initialize()
    {
        for (int l = 0; l < weights.Length; l++)
        {
            int inputCount = layers[l];
            int outputCount = layers[l + 1];

            weights[l] = new float[outputCount][];
            biases[l] = new float[outputCount];

            float scale = Mathf.Sqrt(2f / inputCount);

            for (int j = 0; j < outputCount; j++)
            {
                weights[l][j] = new float[inputCount];

                for (int i = 0; i < inputCount; i++)
                {
                    weights[l][j][i] =
                        UnityEngine.Random.Range(-1f, 1f) * scale;
                }
            }
        }
    }

    public float[] Predict(float[] state)
    {
        if (state == null || state.Length != layers[0])
            throw new ArgumentException("Invalid input state size.");

        float[] activation = (float[])state.Clone();

        for (int l = 0; l < weights.Length; l++)
        {
            float[] output = new float[layers[l + 1]];

            for (int j = 0; j < output.Length; j++)
            {
                float sum = biases[l][j];

                for (int i = 0; i < activation.Length; i++)
                    sum += weights[l][j][i] * activation[i];

                output[j] = l == weights.Length - 1
                    ? sum
                    : Mathf.Max(0f, sum);
            }

            activation = output;
        }

        return activation;
    }

    public void Train(
        float[] state,
        float[] targetValues,
        float learningRate)
    {
        if (state == null || state.Length != layers[0])
            throw new ArgumentException("Invalid state size.");

        if (targetValues == null ||
            targetValues.Length != layers[layers.Length - 1])
            throw new ArgumentException("Invalid target size.");

        int layerCount = weights.Length;

        float[][] activations = new float[layerCount + 1][];
        float[][] preActivations = new float[layerCount][];

        activations[0] = (float[])state.Clone();

        // Forward pass
        for (int l = 0; l < layerCount; l++)
        {
            int outputCount = layers[l + 1];

            activations[l + 1] = new float[outputCount];
            preActivations[l] = new float[outputCount];

            for (int j = 0; j < outputCount; j++)
            {
                float sum = biases[l][j];

                for (int i = 0; i < layers[l]; i++)
                    sum += weights[l][j][i] * activations[l][i];

                preActivations[l][j] = sum;

                activations[l + 1][j] =
                    l == layerCount - 1
                        ? sum
                        : Mathf.Max(0f, sum);
            }
        }

        // Backward pass with Huber-style error clipping
        float[][] deltas = new float[layerCount][];

        for (int l = layerCount - 1; l >= 0; l--)
        {
            deltas[l] = new float[layers[l + 1]];

            for (int j = 0; j < layers[l + 1]; j++)
            {
                float gradient;

                if (l == layerCount - 1)
                {
                    float error = activations[l + 1][j] - targetValues[j];
                    gradient = Mathf.Clamp(error, -GradientClip, GradientClip);
                }
                else
                {
                    gradient = 0f;

                    for (int k = 0; k < layers[l + 2]; k++)
                    {
                        gradient +=
                            weights[l + 1][k][j] * deltas[l + 1][k];
                    }

                    if (preActivations[l][j] <= 0f)
                        gradient = 0f;
                    else
                        gradient = Mathf.Clamp(gradient, -GradientClip, GradientClip);
                }

                deltas[l][j] = gradient;
            }
        }

        // Update weights and biases
        for (int l = 0; l < layerCount; l++)
        {
            for (int j = 0; j < layers[l + 1]; j++)
            {
                float delta = deltas[l][j];
                if (Mathf.Abs(delta) < 1e-8f)
                    continue;

                biases[l][j] -= learningRate * delta;

                for (int i = 0; i < layers[l]; i++)
                {
                    float grad = Mathf.Clamp(delta * activations[l][i], -GradientClip, GradientClip);
                    weights[l][j][i] -= learningRate * grad;
                }
            }
        }
    }

    public void CopyFrom(QNetwork other)
    {
        if (other == null ||
            other.layers.Length != layers.Length)
            throw new ArgumentException("Incompatible network.");

        for (int l = 0; l < layers.Length; l++)
        {
            if (layers[l] != other.layers[l])
                throw new ArgumentException("Network sizes differ.");
        }

        for (int l = 0; l < weights.Length; l++)
        {
            for (int j = 0; j < weights[l].Length; j++)
            {
                Array.Copy(
                    other.weights[l][j],
                    weights[l][j],
                    weights[l][j].Length
                );
            }

            Array.Copy(
                other.biases[l],
                biases[l],
                biases[l].Length
            );
        }
    }

    public float[] ExportParameters()
    {
        int parameterCount = 0;

        for (int l = 0; l < weights.Length; l++)
        {
            for (int j = 0; j < weights[l].Length; j++)
                parameterCount += weights[l][j].Length;

            parameterCount += biases[l].Length;
        }

        float[] parameters = new float[parameterCount];
        int index = 0;

        for (int l = 0; l < weights.Length; l++)
        {
            for (int j = 0; j < weights[l].Length; j++)
            {
                for (int i = 0; i < weights[l][j].Length; i++)
                    parameters[index++] = weights[l][j][i];
            }

            for (int j = 0; j < biases[l].Length; j++)
                parameters[index++] = biases[l][j];
        }

        return parameters;
    }

    public bool ImportParameters(float[] parameters)
    {
        if (parameters == null ||
            parameters.Length != ExportParameters().Length)
            return false;

        int index = 0;

        for (int l = 0; l < weights.Length; l++)
        {
            for (int j = 0; j < weights[l].Length; j++)
            {
                for (int i = 0; i < weights[l][j].Length; i++)
                    weights[l][j][i] = parameters[index++];
            }

            for (int j = 0; j < biases[l].Length; j++)
                biases[l][j] = parameters[index++];
        }

        return true;
    }
}
