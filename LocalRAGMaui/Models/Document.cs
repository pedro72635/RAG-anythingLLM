using System.Text.Json.Serialization;

namespace LocalRAGMaui.Models
{
    public class Document
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("orginal_filename")]
        public string OriginalFilename { get; set; }

        // Para docs del workspace el campo es "docpath" en lugar de "location"
        [JsonPropertyName("location")]
        public string Location { get; set; }

        [JsonPropertyName("docpath")]
        public string DocPath { get; set; }

        [JsonPropertyName("filename")]
        public string Filename { get; set; }

        // Metadata es un JSON en string que contiene el titulo y otros campos
        [JsonPropertyName("metadata")]
        public string MetadataJson { get; set; }

        // Propiedad calculada: devuelve el titulo desde la fuente disponible
        [JsonIgnore]
        public string DisplayTitle
        {
            get
            {
                if (!string.IsNullOrEmpty(Title)) return Title;
                // Intentar extraer title del metadata JSON
                if (!string.IsNullOrEmpty(MetadataJson))
                {
                    try
                    {
                        var meta = System.Text.Json.JsonDocument.Parse(MetadataJson);
                        if (meta.RootElement.TryGetProperty("title", out var t))
                            return t.GetString();
                    }
                    catch { }
                }
                // Fallback al filename sin hash
                if (!string.IsNullOrEmpty(Filename))
                    return Filename.Contains("-") ? Filename.Substring(0, Filename.LastIndexOf('-')) + ".pdf" : Filename;
                return "Documento sin nombre";
            }
        }

        // Propiedad calculada: ruta para update-embeddings
        [JsonIgnore]
        public string EmbedLocation => !string.IsNullOrEmpty(DocPath) ? DocPath : Location;
    }
}
