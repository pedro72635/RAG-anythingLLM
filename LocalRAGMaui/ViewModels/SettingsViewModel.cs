using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalRAGMaui.Services;
using Microsoft.Maui.Storage;
using System.Threading.Tasks;

namespace LocalRAGMaui.ViewModels
{
    public partial class SettingsViewModel : ObservableObject
    {
        private readonly IAnythingLLMService _llmService;

        [ObservableProperty]
        private string baseUrl;

        [ObservableProperty]
        private string apiKey;

        public SettingsViewModel(IAnythingLLMService llmService)
        {
            _llmService = llmService;
            LoadSettings();
            SaveSettingsCommand = new AsyncRelayCommand(SaveSettingsAsync);
        }

        public IAsyncRelayCommand SaveSettingsCommand { get; }

        private void LoadSettings()
        {
            BaseUrl = Preferences.Default.Get("AnythingLLM_BaseUrl", "http://localhost:3001");
            ApiKey = Preferences.Default.Get("AnythingLLM_ApiKey", "");
            
            // Aplicar configuracion inicial
            _llmService.UpdateConfiguration(BaseUrl, ApiKey);
        }

        private async Task SaveSettingsAsync()
        {
            Preferences.Default.Set("AnythingLLM_BaseUrl", BaseUrl);
            Preferences.Default.Set("AnythingLLM_ApiKey", ApiKey);

            _llmService.UpdateConfiguration(BaseUrl, ApiKey);

            await App.Current.MainPage.DisplayAlert("Éxito", "Configuración guardada correctamente.", "OK");
        }
    }
}
