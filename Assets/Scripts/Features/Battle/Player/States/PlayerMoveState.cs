using Features.Battle.Player;

public class PlayerMoveState : PlayerState
{
    public PlayerMoveState(PlayerController player) : base(player)
    {
    }

    public override void Enter()
    {
        player.SetMoving(true);
    }

    public override void Update()
    {
        if (!player.HasMoveInput)
        {
            player.ChangeState(player.IdleState);
            return;
        }

        player.Move();
    }

    public override void Exit()
    {
        player.SetMoving(false);
    }
}
