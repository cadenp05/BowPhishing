using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface StateInterface
{
    // What to do when changing to this state
    public void Enter();

    // What to do while in this state
    public void Update();

    public void FixedUpdate();

    // What to do when leaving this state
    public void Exit();
}
