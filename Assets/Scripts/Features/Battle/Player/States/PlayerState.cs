
using Features.Battle.Player;

public abstract class PlayerState
{
    protected readonly PlayerController player;
    
    protected PlayerState(PlayerController player)
    {
        this.player = player;
    }
    
    public virtual void Enter()
    {
        
    }
    
    public virtual void Update()
    {
        
    }
    
    public virtual void Exit()
    {
        
    }
}
