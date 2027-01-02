using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A series of random values that only depends on its seed and on what was chosen with it before, no matter what else uses UnityEngine.Random in the meantime.
/// </summary>
public class RandomStream
{
    public Random.State State { get; private set; }

    public RandomStream(int seed)
    {
        Random.State previousState = Random.state;
        Random.InitState(seed);
        State = Random.state;
        Random.state = previousState;
    }

    /// <summary>
    /// Executes the given function. Within it, UnityEngine.Random continues the values of this stream.
    /// </summary>
    public void Run(System.Action action)
    {
        Random.State previousState = Random.state;
        Random.state = State;
        try
        {
            action();
        }
        finally
        {
            State = Random.state;
            Random.state = previousState;
        }
    }

    /// <summary>
    /// Same as Run(), but for a function that chooses something.
    /// </summary>
    public T Choose<T>(System.Func<T> choose)
    {
        T choice = default;
        Run(() => choice = choose());
        return choice;
    }
}
