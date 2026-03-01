using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalRAGMaui.Models;
using LocalRAGMaui.Services;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace LocalRAGMaui.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly IAnythingLLMService _llmService;

        [ObservableProperty]
        private ObservableCollection<Workspace> workspaces = new();

        [ObservableProperty]
        private bool isBusy;

        [ObservableProperty]
        private string newWorkspaceName;

        public MainViewModel(IAnythingLLMService llmService)
        {
            _llmService = llmService;
            
            // Cargar configuración guardada al inicio de la aplicación
            var baseUrl = Microsoft.Maui.Storage.Preferences.Default.Get("AnythingLLM_BaseUrl", "http://localhost:3001");
            var apiKey = Microsoft.Maui.Storage.Preferences.Default.Get("AnythingLLM_ApiKey", "");
            _llmService.UpdateConfiguration(baseUrl, apiKey);
            
            LoadWorkspacesCommand = new AsyncRelayCommand(LoadWorkspacesAsync);
            CreateWorkspaceCommand = new AsyncRelayCommand(CreateWorkspaceAsync);
            DeleteWorkspaceCommand = new AsyncRelayCommand<Workspace>(DeleteWorkspaceAsync);
            RenameWorkspaceCommand = new AsyncRelayCommand<Workspace>(RenameWorkspaceAsync);
        }

        public IAsyncRelayCommand LoadWorkspacesCommand { get; }
        public IAsyncRelayCommand CreateWorkspaceCommand { get; }
        public IAsyncRelayCommand<Workspace> DeleteWorkspaceCommand { get; }
        public IAsyncRelayCommand<Workspace> RenameWorkspaceCommand { get; }

        private async Task LoadWorkspacesAsync()
        {
            if (IsBusy) return;
            IsBusy = true;

            try
            {
                var result = await _llmService.GetWorkspacesAsync();
                Workspaces.Clear();
                foreach (var ws in result)
                {
                    Workspaces.Add(ws);
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task CreateWorkspaceAsync()
        {
            if (string.IsNullOrWhiteSpace(NewWorkspaceName) || IsBusy) return;
            IsBusy = true;

            try
            {
                var ws = await _llmService.CreateWorkspaceAsync(NewWorkspaceName);
                if (ws != null)
                {
                    Workspaces.Add(ws);
                    NewWorkspaceName = string.Empty;
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task DeleteWorkspaceAsync(Workspace workspace)
        {
            if (workspace == null || IsBusy) return;
            IsBusy = true;

            try
            {
                var success = await _llmService.DeleteWorkspaceAsync(workspace.Slug);
                if (success)
                {
                    Workspaces.Remove(workspace);
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task RenameWorkspaceAsync(Workspace workspace)
        {
            if (workspace == null || IsBusy) return;

            var newName = await Microsoft.Maui.Controls.Application.Current.MainPage.DisplayPromptAsync(
                "Renombrar Workspace", 
                "Introduce el nuevo nombre para este workspace:", 
                "Guardar", 
                "Cancelar", 
                initialValue: workspace.Name);

            if (!string.IsNullOrWhiteSpace(newName) && newName != workspace.Name)
            {
                IsBusy = true;
                try
                {
                    var success = await _llmService.RenameWorkspaceAsync(workspace.Slug, newName);
                    if (success)
                    {
                        var index = Workspaces.IndexOf(workspace);
                        if (index >= 0)
                        {
                            workspace.Name = newName;
                            // Forzar refresco UI eliminando e insertando la referencia si no es Observable
                            Workspaces.RemoveAt(index);
                            Workspaces.Insert(index, workspace);
                        }
                    }
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }
    }
}
