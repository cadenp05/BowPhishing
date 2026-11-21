using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StateMachine
{

    private StateInterface currentState;

    public void Initialize(StateInterface startingState)
    {
        currentState = startingState;
        currentState.Enter();
    }

    public void ChangeState(StateInterface newState)
    {
        currentState?.Exit();
        currentState = newState;
        currentState?.Enter();
    }

    public void Update()
    {
        currentState?.Update();
    }

    public void FixedUpdate()
    {
        currentState?.FixedUpdate();
    }
}
