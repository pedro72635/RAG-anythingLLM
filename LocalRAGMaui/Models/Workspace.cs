using System.Text.Json.Serialization;

namespace LocalRAGMaui.Models
{
    public class Workspace
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("slug")]
        public string Slug { get; set; }

        [JsonPropertyName("createdAt")]
        public string CreatedAt { get; set; }

        [JsonPropertyName("openAiPrompt")]
        public string OpenAiPrompt { get; set; }

        [JsonPropertyName("similarityThreshold")]
        public double SimilarityThreshold { get; set; } = 0.25;

        [JsonPropertyName("openAiHistory")]
        public int OpenAiHistory { get; set; } = 20;

        [JsonPropertyName("chatMode")]
        public string ChatMode { get; set; } = "chat";

        [JsonPropertyName("queryRefusalResponse")]
        public string QueryRefusalResponse { get; set; }
    }
}
