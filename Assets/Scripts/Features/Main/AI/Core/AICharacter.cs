public class AICharacter
{ 
    public AICharacterConfig Config { get; private set; }

    public AICharacter(AICharacterConfig config)
    {
        Config = config;
    }
}