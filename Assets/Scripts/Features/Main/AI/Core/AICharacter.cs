using System.Collections.Generic;

public class AICharacter
{
    private const int RecentTurns = 8;
    private readonly Queue<AIMessage> recentMessages = new Queue<AIMessage>();

    public AICharacterConfig Config { get; }
    public MemNetApi Memory { get; private set; }
    public AffectionService Affection { get; }
    public DiaryService Diary { get; }
    public bool HasRecentMessages => recentMessages.Count > 0;
    public IEnumerable<AIMessage> RecentMessages => recentMessages;

    public AICharacter(AICharacterConfig config)
    {
        Config = config;
        Affection = AffectionService.Open(config);
        Diary = DiaryService.Open(config);
        ReloadMemory();
    }

    internal void ReloadMemory() => Memory = MemNetApi.Create(Config.characterId);

    //用来保留短期记忆
    public void AddTurn(string input, string replyJson)
    {
        recentMessages.Enqueue(new AIMessage("user", input));
        recentMessages.Enqueue(new AIMessage("assistant", replyJson));
        while (recentMessages.Count > RecentTurns * 2)
        {
            recentMessages.Dequeue();
            recentMessages.Dequeue();
        }
    }
}
