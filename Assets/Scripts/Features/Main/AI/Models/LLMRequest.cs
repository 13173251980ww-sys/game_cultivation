using System;
using System.Collections.Generic;

[Serializable]
public class LLMRequest
{
    public string model;

    public List<AIMessage> messages = new List<AIMessage>();

    public float temperature;

    public Thinking thinking = new Thinking();
    
    public ResponseFormat response_format = new ResponseFormat();

    [Serializable]
    public class Thinking
    {
        public string type = "disabled";
    }
    
    [Serializable]
    public class ResponseFormat
    {
        public string type = "json_object";
    }
}
