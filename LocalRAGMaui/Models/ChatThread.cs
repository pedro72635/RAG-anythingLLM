using System.Text.Json.Serialization;

namespace LocalRAGMaui.Models
{
    public class ChatThread
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("slug")]
        public string Slug { get; set; }
        
        [JsonPropertyName("workspaceId")]
        public int WorkspaceId { get; set; }
    }
}
