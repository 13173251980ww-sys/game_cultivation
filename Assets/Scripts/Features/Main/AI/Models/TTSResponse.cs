using System;

[Serializable]
public class TTSResponse
{
    public Output output;

    [Serializable]
    public class Output
    {
        public Audio audio;
    }

    [Serializable]
    public class Audio
    {
        public string url;
    }
}