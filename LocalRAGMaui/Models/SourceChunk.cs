using System.Text.Json.Serialization;

namespace LocalRAGMaui.Models
{
    public class SourceChunk
    {
        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("url")]
        public string Url { get; set; }

        [JsonPropertyName("docSource")]
        public string DocSource { get; set; }

        [JsonPropertyName("docAuthor")]
        public string DocAuthor { get; set; }

        [JsonPropertyName("text")]
        public string Text { get; set; }

        [JsonPropertyName("score")]
        public double Score { get; set; }

        [JsonPropertyName("_distance")]
        public double Distance { get; set; }

        [JsonPropertyName("metadata")]
        public ChunkMetadata Metadata { get; set; }

        // Propiedades calculadas para la UI
        public string ScoreLabel => $"{Score:P0}";
        public string SourceLabel => !string.IsNullOrEmpty(DocSource) ? DocSource : Url ?? "—";
        public string PageLabel => Metadata?.Page != null ? $"Pág. {Metadata.Page}" : null;
        public bool HasPage => Metadata?.Page != null;
        // Muestra solo el fragmento limpio (elimina la cabecera de metadatos de AnythingLLM)
        public string CleanText 
        {
            get 
            {
                if (string.IsNullOrEmpty(Text)) return "—";
                var idx = Text.IndexOf("</document_metadata>");
                return idx >= 0 ? Text.Substring(idx + 20).Trim() : Text.Trim();
            }
        }
    }

    public class ChunkMetadata
    {
        [JsonPropertyName("page")]
        public int? Page { get; set; }

        [JsonPropertyName("chunkId")]
        public string ChunkId { get; set; }

        [JsonPropertyName("loc")]
        public object Location { get; set; } 
    }
}
