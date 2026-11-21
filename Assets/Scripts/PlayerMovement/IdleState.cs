using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IdleState : StateInterface
{
    public PlayerMovementHandler player;

    public IdleState(PlayerMovementHandler player)
    {
        this.player = player;
    }

    public void Enter()
    {
        player.anim.SetBool("isMoving", false);
        player.anim.SetBool("isGrounded", true);
    }

    public void Update()
    {
        if (player.IsMoving())
        {
            player.stateMachine.ChangeState(new WalkState(player));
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
