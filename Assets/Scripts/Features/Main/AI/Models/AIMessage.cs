using System;

[Serializable]
public class AIMessage
{
    public string role;
    public string content;

    public AIMessage(string role, string content)
    {
        this.role = role;
        this.content = content;
    }
}