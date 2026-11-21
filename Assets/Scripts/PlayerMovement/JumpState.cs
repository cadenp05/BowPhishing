using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class JumpState : StateInterface
{
    public PlayerMovementHandler player;

    public JumpState(PlayerMovementHandler player)
    {
        this.player = player;
    }

    public void Enter()
    {
        player.anim.SetTrigger("Jump");
        player.anim.SetBool("isGrounded", false);
    }

    public void Update()
    {
        if (player.IsGrounded())
        {
            if (player.IsMoving())
            {
                player.stateMachine.ChangeState(new WalkState(player));
            }
            else
            {
                player.stateMachine.ChangeState(new IdleState(player));
            }
            
            return;
        }
    }

    public void FixedUpdate()
    {
        player.MovePlayer();
    }

    public void Exit()
    {
        player.anim.SetBool("isGrounded", true);
    }
}
