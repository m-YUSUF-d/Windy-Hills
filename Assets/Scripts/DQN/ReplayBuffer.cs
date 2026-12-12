using System;
using System.Collections.Generic;
using UnityEngine;

public class ReplayBuffer
{
    private readonly Experience[] experiences;
    private readonly int capacity;

    private int position;
    private int count;

    public int Count => count;
    public int Capacity => capacity;

    public ReplayBuffer(int capacity)
    {
        if (capacity <= 0)
            throw new ArgumentException("Capacity must be positive.");

        this.capacity = capacity;
        experiences = new Experience[capacity];
    }

    public void Add(Experience experience)
    {
        if (experience == null)
            return;

        experiences[position] = experience;

        position = (position + 1) % capacity;

        if (count < capacity)
            count++;
    }

    public List<Experience> Sample(int batchSize)
    {
        if (batchSize <= 0 || count < batchSize)
            return new List<Experience>();

        List<Experience> batch = new List<Experience>();
        HashSet<int> selectedIndices = new HashSet<int>();

        while (batch.Count < batchSize)
        {
            int index = UnityEngine.Random.Range(0, count);

            if (selectedIndices.Add(index))
                batch.Add(experiences[index]);
        }

        return batch;
    }

    public void Clear()
    {
        Array.Clear(experiences, 0, experiences.Length);

        position = 0;
        count = 0;
    }
}
