using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WalkState : StateInterface
{
    public PlayerMovementHandler player;

    public WalkState(PlayerMovementHandler player)
    {
        this.player = player;
    }

    public void Enter()
    {
        player.anim.SetBool("isMoving", true);
    }

    public void Update()
    {
        if (!player.IsMoving())
        {
            player.stateMachine.ChangeState(new IdleState(player));
            return;
        }

        if (!player.IsGrounded())
        {
            player.stateMachine.ChangeState(new JumpState(player));
            return;
        }
    }

    public void FixedUpdate()
    {
        player.MovePlayer();
    }

    public void Exit()
    {
        
    }
}
