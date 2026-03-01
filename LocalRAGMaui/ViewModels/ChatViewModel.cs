using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalRAGMaui.Models;
using LocalRAGMaui.Services;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;
using System.IO;

namespace LocalRAGMaui.ViewModels
{
    public partial class ChatViewModel : ObservableObject
    {
        private readonly IAnythingLLMService _llmService;
        private string _threadSlug;

        public Workspace CurrentWorkspace { get; set; }

        [ObservableProperty]
        private ObservableCollection<ChatMessage> messages = new();

        [ObservableProperty]
        private ObservableCollection<Document> documents = new();

        [ObservableProperty]
        private string inputText;

        [ObservableProperty]
        private string systemPrompt;

        [ObservableProperty]
        private bool isBusy;

        [ObservableProperty]
        private string interactionMode = "chat"; // "chat" or "query"
        
        [ObservableProperty]
        private string inputLinkUrl;

        [ObservableProperty]
        private ObservableCollection<ChatThread> threads = new();

        private ChatThread _selectedThread;
        public ChatThread SelectedThread
        {
            get => _selectedThread;
            set
            {
                if (SetProperty(ref _selectedThread, value))
                {
                    OnThreadSelected(value);
                }
            }
        }

        public ChatViewModel(IAnythingLLMService llmService)
        {
            _llmService = llmService;
            SendMessageCommand = new AsyncRelayCommand(SendMessageAsync);
            UpdateSystemPromptCommand = new AsyncRelayCommand(UpdateSystemPromptAsync);
            UploadDocumentCommand = new AsyncRelayCommand(UploadDocumentAsync);
            UploadLinkCommand = new AsyncRelayCommand(UploadLinkActionAsync);
            MoveExistingDocumentCommand = new AsyncRelayCommand(MoveExistingDocumentAsync);
            NewThreadCommand = new RelayCommand(CreateNewThreadLocal);
            DeleteThreadCommand = new AsyncRelayCommand<ChatThread>(DeleteThreadAsync);
            RemoveDocumentCommand = new AsyncRelayCommand<Document>(RemoveDocumentAsync);
            MoveDocumentCommand = new AsyncRelayCommand<Document>(MoveDocumentAsync);
            ToggleSourcesCommand = new RelayCommand<ChatMessage>(msg => { if (msg != null) msg.ShowSources = !msg.ShowSources; });
        }

        public IAsyncRelayCommand SendMessageCommand { get; }
        public IAsyncRelayCommand UpdateSystemPromptCommand { get; }
        public IAsyncRelayCommand UploadDocumentCommand { get; }
        public IAsyncRelayCommand UploadLinkCommand { get; }
        public IAsyncRelayCommand MoveExistingDocumentCommand { get; }
        public IRelayCommand NewThreadCommand { get; }
        public IAsyncRelayCommand<ChatThread> DeleteThreadCommand { get; }
        public IAsyncRelayCommand<Document> RemoveDocumentCommand { get; }
        public IAsyncRelayCommand<Document> MoveDocumentCommand { get; }
        public IRelayCommand<ChatMessage> ToggleSourcesCommand { get; }

        public void Initialize(Workspace workspace)
        {
            CurrentWorkspace = workspace;
            _threadSlug = null;
            Messages.Clear();
            Documents.Clear();
            SystemPrompt = "Eres un asistente de IA útil."; 
            
            Task.Run(async () =>
            {
                await LoadDocumentsAsync();
                await LoadThreadsAndSelectAsync(workspace.Slug);
            });
        }

        private async Task LoadDocumentsAsync()
        {
            if (CurrentWorkspace == null) return;
            var docs = await _llmService.GetWorkspaceDocumentsAsync(CurrentWorkspace.Slug);
            if (docs == null) return;
            
            Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
            {
                Documents.Clear();
                foreach (var doc in docs)
                {
                    if (doc != null) Documents.Add(doc);
                }
            });
        }

        private async Task LoadThreadsAsync()
        {
            if (CurrentWorkspace == null) return;
            var history = await _llmService.GetWorkspaceThreadsAsync(CurrentWorkspace.Slug);
            if (history == null) return;

            Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
            {
                Threads.Clear();
                foreach (var th in history)
                {
                    if (th != null && !string.IsNullOrEmpty(th.Slug))
                    {
                        if (string.IsNullOrEmpty(th.Name))
                            th.Name = $"Conversación {Threads.Count + 1}";
                        Threads.Add(th);
                    }
                }
            });
        }

        // Carga threads y decide si hay que crear uno nuevo, todo secuencial
        private async Task LoadThreadsAndSelectAsync(string slug)
        {
            if (CurrentWorkspace == null) return;
            var history = await _llmService.GetWorkspaceThreadsAsync(slug);
            var threadList = history ?? new List<ChatThread>();

            // Filtrar threads válidos
            var valid = threadList.Where(t => t != null && !string.IsNullOrEmpty(t.Slug)).ToList();
            for (int i = 0; i < valid.Count; i++)
                if (string.IsNullOrEmpty(valid[i].Name))
                    valid[i].Name = $"Conversación {i + 1}";

            await Microsoft.Maui.ApplicationModel.MainThread.InvokeOnMainThreadAsync(async () =>
            {
                Threads.Clear();
                foreach (var th in valid)
                    Threads.Add(th);

                if (Threads.Count == 0)
                {
                    // No hay hilos previos → crear uno nuevo
                    try
                    {
                        _threadSlug = await _llmService.CreateThreadAsync(slug);
                    }
                    catch (Exception) { }
                }
                else
                {
                    // Ya existen hilos → seleccionar el primero, no crear más
                    SelectedThread = Threads[0];
                }
            });
        }

        private async void OnThreadSelected(ChatThread thread)
        {
            if (thread != null)
            {
                _threadSlug = thread.Slug;
                Messages.Clear();
                
                // Cargar mensajes pasados
                var history = await _llmService.GetThreadHistoryAsync(CurrentWorkspace.Slug, thread.Slug);
                
                Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (history != null && history.Count > 0)
                    {
                        foreach (var msg in history)
                        {
                            Messages.Add(msg);
                        }
                    }
                    else
                    {
                        Messages.Add(new ChatMessage { Role = "assistant", Content = $"Has retomado la conversación: {thread.Name}\n(El histórico empezará ahora)" });
                    }
                });
            }
        }
        private void CreateNewThreadLocal()
        {
            _threadSlug = null;
            Messages.Clear();
            SelectedThread = null;
            Messages.Add(new ChatMessage { Role = "assistant", Content = "Nueva conversación lista. En cuanto envíes un mensaje se guardará en tu historial." });
        }

        private async Task DeleteThreadAsync(ChatThread thread)
        {
            if (thread == null || string.IsNullOrEmpty(thread.Slug)) return;

            bool success = await _llmService.DeleteThreadAsync(CurrentWorkspace.Slug, thread.Slug);
            if (success)
            {
                Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
                {
                    Threads.Remove(thread);
                    if (_threadSlug == thread.Slug)
                    {
                        CreateNewThreadLocal();
                    }
                });
            }
            else
            {
                Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
                {
                    Messages.Add(new ChatMessage { Role = "assistant", Content = $"Error al intentar borrar la conversación {thread.Name}" });
                });
            }
        }

        private async Task SendMessageAsync()
        {
            if (string.IsNullOrWhiteSpace(InputText) || CurrentWorkspace == null || IsBusy) return;
            
            var userMsg = new ChatMessage { Role = "user", Content = InputText };
            var messageToSend = InputText;
            InputText = string.Empty;

            Messages.Add(userMsg);
            
            IsBusy = true;

            try
            {
                bool isNewThread = string.IsNullOrEmpty(_threadSlug);
                if (isNewThread)
                {
                    _threadSlug = await _llmService.CreateThreadAsync(CurrentWorkspace.Slug);
                }

                // En modo chat, sincronizar el system prompt con AnythingLLM antes de enviar
                if (InteractionMode.ToLower() == "chat" && !string.IsNullOrWhiteSpace(SystemPrompt))
                    await _llmService.UpdateSystemPromptAsync(CurrentWorkspace.Slug, SystemPrompt);

                var response = await _llmService.SendThreadChatAsync(CurrentWorkspace.Slug, _threadSlug, messageToSend, InteractionMode, SystemPrompt);
                Messages.Add(response);
                
                if (isNewThread)
                {
                    await LoadThreadsAsync();
                }
            }
            catch (Exception ex)
            {
                Messages.Add(new ChatMessage { Role = "assistant", Content = $"Error interno en la App: {ex.Message}" });
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task UpdateSystemPromptAsync()
        {
            if (CurrentWorkspace == null || IsBusy) return;
            IsBusy = true;
            try
            {
                await _llmService.UpdateSystemPromptAsync(CurrentWorkspace.Slug, SystemPrompt);
                // Mostrar notificación o toast si es necesario
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task UploadDocumentAsync()
        {
            if (CurrentWorkspace == null || IsBusy) return;
            IsBusy = true;
            try
            {
                var result = await FilePicker.Default.PickAsync();
                if (result != null)
                {
                    string uploadedLocation = await _llmService.UploadDocumentAsync(result.FullPath);
                    if (!string.IsNullOrEmpty(uploadedLocation))
                    {
                        // 1. Obtener los documentos actuales del workspace
                        var existingDocs = await _llmService.GetWorkspaceDocumentsAsync(CurrentWorkspace.Slug);
                        var documentHrefs = new System.Collections.Generic.List<string>();
                        
                        if (existingDocs != null)
                        {
                            foreach(var d in existingDocs)
                            {
                                if (!string.IsNullOrEmpty(d.Location)) documentHrefs.Add(d.Location);
                            }
                        }
                        
                        // 2. Añadir el nuevo
                        if (!documentHrefs.Contains(uploadedLocation))
                        {
                            documentHrefs.Add(uploadedLocation);
                        }

                            // Solo actualizamos embeddings, que es lo que asigna a workspace en AnythingLLM
                            bool success = await _llmService.UpdateEmbeddingsAsync(CurrentWorkspace.Slug, uploadedLocation);
                            
                            if (success)
                            {
                                await Task.Delay(2000); // ⏱️ Dar tiempo a AnythingLLM a indexar antes de refrescar la UI
                                await LoadDocumentsAsync();
                                
                                Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
                                {
                                    Messages.Add(new ChatMessage { Role = "assistant", Content = $"Documento subido e indexado con éxito." });
                                });
                            }
                    }
                }
            }
            catch (Exception ex)
            {
                Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
                {
                    Messages.Add(new ChatMessage { Role = "assistant", Content = $"Error subiendo archivo: {ex.Message}" });
                });
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task UploadLinkActionAsync()
        {
            if (string.IsNullOrWhiteSpace(InputLinkUrl)) return;
            if (CurrentWorkspace == null)
            {
                await Microsoft.Maui.ApplicationModel.MainThread.InvokeOnMainThreadAsync(() =>
                    Microsoft.Maui.Controls.Application.Current.MainPage.DisplayAlert("Aviso", "Selecciona un workspace primero", "OK"));
                return;
            }

            IsBusy = true;
            try
            {
                var url = InputLinkUrl.Trim();
                InputLinkUrl = string.Empty; // Limpiar UI

                var uploadedLocation = await _llmService.UploadLinkAsync(url);
                if (!string.IsNullOrEmpty(uploadedLocation))
                {
                    bool success = await _llmService.UpdateEmbeddingsAsync(CurrentWorkspace.Slug, uploadedLocation);
                    if (success)
                    {
                        await Task.Delay(2000); // ⏱️ Dar tiempo a AnythingLLM para extraer web/Youtube
                        await LoadDocumentsAsync();
                        Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
                        {
                            Microsoft.Maui.Controls.Application.Current.MainPage.DisplayAlert("Éxito", "Enlace procesado y añadido al workspace.", "OK");
                        });
                    }
                }
            }
            catch (Exception) { }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task MoveExistingDocumentAsync()
        {
            if (CurrentWorkspace == null || IsBusy) return;
            IsBusy = true;
            try
            {
                var globalDocs = await _llmService.GetGlobalDocumentsAsync();
                if (globalDocs == null || globalDocs.Count == 0)
                {
                    Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
                    {
                        App.Current.MainPage.DisplayAlert("Información", "No hay documentos disponibles en el servidor global.", "OK");
                    });
                    return;
                }

                // Extraemos los nombres y las rutas para el menú desplegable
                var docNames = new System.Collections.Generic.List<string>();
                var docDict = new System.Collections.Generic.Dictionary<string, string>(); // Name -> Location

                foreach (var d in globalDocs)
                {
                    if (!string.IsNullOrEmpty(d.Title) && !string.IsNullOrEmpty(d.Location))
                    {
                        var display = $"{d.Title} ({d.Location.Split('/')[0]})";
                        docNames.Add(display);
                        docDict[display] = d.Location;
                    }
                }

                var arrOptions = docNames.ToArray();
                if (arrOptions.Length == 0) return;

                var selectedName = await App.Current.MainPage.DisplayActionSheet("Selecciona documento para mover", "Cancelar", null, arrOptions);
                if (string.IsNullOrEmpty(selectedName) || selectedName == "Cancelar") return;
                
                string targetLocation = docDict[selectedName];
                
                // Efectuar el movimimiento (Embeds asigna internamente el documento)
                bool success = await _llmService.UpdateEmbeddingsAsync(CurrentWorkspace.Slug, targetLocation);
                if (success)
                {
                    await Task.Delay(2000); // ⏱️ Tiempo para que el servidor de DB lo aplique visualmente
                    await LoadDocumentsAsync();
                    Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
                    {
                        Messages.Add(new ChatMessage { Role = "assistant", Content = $"Documento '{selectedName}' movido e indexado con éxito a {CurrentWorkspace.Name}." });
                    });
                }
            }
            catch (Exception ex)
            {
                Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
                {
                    Messages.Add(new ChatMessage { Role = "assistant", Content = $"Error moviendo archivo: {ex.Message}" });
                });
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task RemoveDocumentAsync(Document document)
        {
            if (document == null || string.IsNullOrEmpty(document.Location)) return;
            
            bool confirm = await Microsoft.Maui.ApplicationModel.MainThread.InvokeOnMainThreadAsync(() => 
                App.Current.MainPage.DisplayAlert("Eliminar", $"¿Quitar el documento '{document.Title}' de este workspace?", "Sí", "No"));

            if (!confirm) return;

            IsBusy = true;
            try
            {
                bool success = await _llmService.RemoveDocumentFromWorkspaceAsync(CurrentWorkspace.Slug, document.Location);
                if (success)
                {
                    await LoadDocumentsAsync();
                    Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
                    {
                        Messages.Add(new ChatMessage { Role = "assistant", Content = $"El documento '{document.Title}' fue quitado del workspace." });
                    });
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task MoveDocumentAsync(Document document)
        {
            if (document == null || string.IsNullOrEmpty(document.Location)) return;
            IsBusy = true;
            
            try
            {
                var workspaces = await _llmService.GetWorkspacesAsync();
                if (workspaces == null || workspaces.Count == 0) return;
                
                var wsNames = new System.Collections.Generic.List<string>();
                var wsDict = new System.Collections.Generic.Dictionary<string, string>(); // Name -> Slug

                foreach (var w in workspaces)
                {
                    if (w.Slug != CurrentWorkspace.Slug)
                    {
                        wsNames.Add(w.Name);
                        wsDict[w.Name] = w.Slug;
                    }
                }

                if (wsNames.Count == 0)
                {
                    Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
                        App.Current.MainPage.DisplayAlert("Mover", "No hay otros Workspaces disponibles.", "OK"));
                    return;
                }

                var arrOptions = wsNames.ToArray();
                var selectedName = await Microsoft.Maui.ApplicationModel.MainThread.InvokeOnMainThreadAsync(() => 
                    App.Current.MainPage.DisplayActionSheet("Mover a workspace:", "Cancelar", null, arrOptions));

                if (string.IsNullOrEmpty(selectedName) || selectedName == "Cancelar") return;

                string targetSlug = wsDict[selectedName];

                bool removed = await _llmService.RemoveDocumentFromWorkspaceAsync(CurrentWorkspace.Slug, document.Location);
                if (removed)
                {
                    bool success = await _llmService.UpdateEmbeddingsAsync(targetSlug, document.Location);
                    if (success)
                    {
                        await Task.Delay(2000); // ⏱️ Garantiza que el backend de AnythingLLM haya terminado el traslado antes de refrescar
                        await LoadDocumentsAsync();
                        Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
                        {
                            Messages.Add(new ChatMessage { Role = "assistant", Content = $"El documento '{document.Title}' ha sido movido a {selectedName}." });
                        });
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
