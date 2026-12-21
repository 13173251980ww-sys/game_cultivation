using Features.Battle.Player;

public class PlayerIdleState : PlayerState
{
    public PlayerIdleState(PlayerController player)
        : base(player)
    {

    }

    public override void Enter()
    {
        player.SetMoving(false);
    }

    public override void Update()
    {
        if (player.HasMoveInput)
        {
            player.ChangeState(player.MoveState);
        }
    }
}
