using System;

public class Experience
{
    public float[] State { get; }
    public int Action { get; }
    public float Reward { get; }
    public float[] NextState { get; }
    public bool Done { get; }

    public Experience(
        float[] state,
        int action,
        float reward,
        float[] nextState,
        bool done)
    {
        State = (float[])state.Clone();
        Action = action;
        Reward = reward;
        NextState = nextState != null
            ? (float[])nextState.Clone()
            : null;
        Done = done;
    }
}
