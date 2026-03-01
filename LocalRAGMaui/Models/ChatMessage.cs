using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace LocalRAGMaui.Models
{
    public class ChatMessage : INotifyPropertyChanged
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } 

        [JsonPropertyName("content")]
        public string Content { get; set; }

        [JsonPropertyName("sources")]
        public List<SourceChunk> Sources { get; set; } = new List<SourceChunk>();
        
        [JsonIgnore]
        public bool IsUser => Role == "user";

        [JsonIgnore]
        public bool IsAssistant => Role == "assistant";

        [JsonIgnore]
        public bool HasSources => IsAssistant && Sources != null && Sources.Count > 0;

        [JsonIgnore]
        public string SourcesButtonLabel => $"📄 Ver fuentes ({Sources?.Count ?? 0})";

        private bool _showSources = false;
        [JsonIgnore]
        public bool ShowSources
        {
            get => _showSources;
            set { _showSources = value; OnPropertyChanged(); OnPropertyChanged(nameof(SourcesButtonLabel)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
