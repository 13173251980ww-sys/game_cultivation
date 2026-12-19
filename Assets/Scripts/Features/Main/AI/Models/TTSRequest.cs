using System;

[Serializable]
public class TTSRequest
{
    public string model;

    public Input input = new Input();

    [Serializable]
    public class Input
    {
        public string text;

        public string voice;

        public string format = "wav";

        public int sample_rate = 24000;

        public string[] language_hints = { "ja" };
    }
}