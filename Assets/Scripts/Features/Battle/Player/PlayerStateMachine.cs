
public class PlayerStateMachine
{
    private PlayerState currentState;

    public void ChangeState(PlayerState newState)
    {
        if (currentState == newState)
            return;

        currentState?.Exit();

        currentState = newState;

        currentState?.Enter();
    }

    public void Update()
    {
        currentState?.Update();
    }
}
