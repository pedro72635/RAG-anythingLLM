using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using LocalRAGMaui.Models;

namespace LocalRAGMaui.Services
{
    public class AnythingLLMService : IAnythingLLMService
    {
        private readonly HttpClient _httpClient;
        private string _baseUrl = "http://localhost:3001";
        private string _apiKey = "";

        public AnythingLLMService()
        {
            _httpClient = new HttpClient();
        }

        public void UpdateConfiguration(string baseUrl, string apiKey)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _apiKey = apiKey;

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (!string.IsNullOrEmpty(_apiKey))
            {
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
            }
        }

        public async Task<List<Workspace>> GetWorkspacesAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/v1/workspaces");
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync();

                try
                {
                    var root = JsonSerializer.Deserialize<WorkspaceListResponse>(json);
                    return root?.Workspaces ?? new List<Workspace>();
                }
                catch (Exception)
                {
                    var list = JsonSerializer.Deserialize<List<Workspace>>(json);
                    return list ?? new List<Workspace>();
                }
            }
            catch (Exception)
            {
                return new List<Workspace>();
            }
        }

        public async Task<Workspace> CreateWorkspaceAsync(string name)
        {
            var payload = new { name = name };
            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseUrl}/api/v1/workspace/new", content);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var root = JsonSerializer.Deserialize<WorkspaceResponse>(json);
                return root?.Workspace;
            }
            return null;
        }

        public async Task<bool> DeleteWorkspaceAsync(string slug)
        {
            var response = await _httpClient.DeleteAsync($"{_baseUrl}/api/v1/workspace/{slug}");
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> RenameWorkspaceAsync(string slug, string newName)
        {
            var payload = new { name = newName };
            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseUrl}/api/v1/workspace/{slug}/update", content);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateSystemPromptAsync(string slug, string prompt)
        {
            var payload = new { openAiPrompt = prompt };
            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseUrl}/api/v1/workspace/{slug}/update", content);
            return response.IsSuccessStatusCode;
        }

        public async Task<List<Document>> GetWorkspaceDocumentsAsync(string slug)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/v1/workspace/{slug}");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var root = JsonSerializer.Deserialize<WorkspaceDocumentsResponse>(json, options);
                    return root?.Workspace?[0]?.Documents
                        ?.Select(d => d.ToDocument()).ToList()
                        ?? new List<Document>();
                }
            }
            catch (Exception) { }
            return new List<Document>();
        }

        public async Task<string> UploadDocumentAsync(string filePath)
        {
            using var form = new MultipartFormDataContent();
            var fileName = Path.GetFileName(filePath);
            using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            using var streamContent = new StreamContent(fileStream);

            streamContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(streamContent, "file", fileName);

            var response = await _httpClient.PostAsync($"{_baseUrl}/api/v1/document/upload", form);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var root = JsonSerializer.Deserialize<UploadResponse>(json, options);
                if (root != null && root.Success && root.Documents != null && root.Documents.Count > 0)
                {
                    var absLocation = root.Documents[0].Location;
                    // update-embeddings necesita la ruta relativa: custom-documents/file.json
                    const string marker = "\\documents\\";
                    int idx = absLocation.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                    return idx >= 0
                        ? absLocation.Substring(idx + marker.Length).Replace('\\', '/')
                        : absLocation.Replace('\\', '/');
                }
            }
            return null;
        }

        public async Task<string> UploadLinkAsync(string linkUrl)
        {
            var payload = new { link = linkUrl };
            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync($"{_baseUrl}/api/v1/document/upload-link", content);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var root = JsonSerializer.Deserialize<UploadResponse>(json, options);

                if (root != null && root.Success && root.Documents != null && root.Documents.Count > 0)
                {
                    var absLocation = root.Documents[0].Location;
                    const string marker = "\\documents\\";
                    int idx = absLocation.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                    return idx >= 0
                        ? absLocation.Substring(idx + marker.Length).Replace('\\', '/')
                        : absLocation.Replace('\\', '/');
                }
            }
            return null;
        }

        public async Task<List<Document>> GetGlobalDocumentsAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/v1/documents");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    // AnythingLLM devuelve un árbol: { localFiles: { name, type:"folder", items:[...] } }
                    var root = JsonSerializer.Deserialize<GlobalDocumentsTreeResponse>(json, options);
                    var result = new List<Document>();
                    if (root?.LocalFiles != null)
                        FlattenDocumentTree(root.LocalFiles, result);
                    return result;
                }
            }
            catch (Exception) { }
            return new List<Document>();
        }

        // Recorre el árbol recursivamente y extrae los documentos hoja con ruta relativa
        // para que las rutas sean: custom-documents/filename.json
        private void FlattenDocumentTree(DocumentNode node, List<Document> result, string parentPath = "")
        {
            if (node == null) return;

            // Para el nodo raíz 'documents', saltamos directamente a sus hijos sin acumular el nombre
            if (node.Type == "folder" && node.Name == "documents" && string.IsNullOrEmpty(parentPath))
            {
                if (node.Items != null)
                    foreach (var child in node.Items)
                        FlattenDocumentTree(child, result, "");
                return;
            }

            string currentPath = string.IsNullOrEmpty(parentPath)
                ? node.Name
                : $"{parentPath}/{node.Name}";

            if (node.Type != "folder" && !string.IsNullOrEmpty(node.Name))
            {
                result.Add(new Document
                {
                    Title = node.Title ?? node.Name,
                    Location = currentPath,
                    Id = node.Id,
                });
            }
            if (node.Items != null)
            {
                foreach (var child in node.Items)
                    FlattenDocumentTree(child, result, currentPath);
            }
        }

        public async Task<bool> RemoveDocumentFromWorkspaceAsync(string slug, string docLocation)
        {
            // La asignación y desasignación en AnythingLLM se hace exclusivamente vía /update-embeddings
            var payload = new { deletes = new[] { docLocation } };
            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseUrl}/api/v1/workspace/{slug}/update-embeddings", content);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateEmbeddingsAsync(string slug, string docLocation)
        {
            var payload = new { adds = new[] { docLocation } };
            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseUrl}/api/v1/workspace/{slug}/update-embeddings", content);
            return response.IsSuccessStatusCode;
        }

        public async Task<List<ChatThread>> GetWorkspaceThreadsAsync(string slug)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/v1/workspace/{slug}");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var root = JsonSerializer.Deserialize<WorkspaceDocumentsResponse>(json, options);
                    if (root?.Workspace != null && root.Workspace.Count > 0)
                    {
                        var workspaceData = root.Workspace[0];
                        return workspaceData.Threads ?? new List<ChatThread>();
                    }
                }
            }
            catch (Exception) { }
            return new List<ChatThread>();
        }

        public async Task<List<ChatMessage>> GetThreadHistoryAsync(string slug, string threadSlug)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/v1/workspace/{slug}/thread/{threadSlug}/chats");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var root = JsonSerializer.Deserialize<ChatHistoryResponse>(json, options);
                    var list = new List<ChatMessage>();

                    if (root?.History != null)
                    {
                        foreach (var item in root.History)
                        {
                            list.Add(new ChatMessage
                            {
                                Role = item.Role,
                                Content = item.Content
                            });
                        }
                    }
                    return list;
                }
            }
            catch (Exception) { }
            return new List<ChatMessage>();
        }

        public async Task<string> CreateThreadAsync(string slug)
        {
            var content = new StringContent("{}", Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseUrl}/api/v1/workspace/{slug}/thread/new", content);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                return doc.RootElement.GetProperty("thread").GetProperty("slug").GetString();
            }
            return null;
        }

        public async Task<bool> DeleteThreadAsync(string slug, string threadSlug)
        {
            var response = await _httpClient.DeleteAsync($"{_baseUrl}/api/v1/workspace/{slug}/thread/{threadSlug}");
            return response.IsSuccessStatusCode;
        }

        public async Task<ChatMessage> SendThreadChatAsync(string slug, string threadSlug, string message, string mode, string originalSystemPrompt = null)
        {
            var payload = new
            {
                message = message,
                mode = mode.ToLower(),
                attachments = new object[0]
            };
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var content = new StringContent(JsonSerializer.Serialize(payload, options), Encoding.UTF8, "application/json");

            string endpoint = string.IsNullOrEmpty(threadSlug) || mode.ToLower() == "query"
                ? $"{_baseUrl}/api/v1/workspace/{slug}/chat"
                : $"{_baseUrl}/api/v1/workspace/{slug}/thread/{threadSlug}/chat";

            // En modo query aplicamos ajustes temporales al workspace
            bool isQueryMode = mode.ToLower() == "query";
            string promptToRestore = null;
            double originalThreshold = 0.25;
            int originalHistory = 20;
            string originalChatMode = "chat";
            string originalRefusal = null;

            if (isQueryMode)
            {
                var settings = await GetWorkspaceSettingsAsync(slug);
                promptToRestore = settings.openAiPrompt;
                originalThreshold = settings.similarityThreshold;
                originalHistory = settings.openAiHistory;
                originalChatMode = settings.chatMode;
                originalRefusal = settings.queryRefusalResponse;

                await UpdateWorkspaceQuerySettingsAsync(slug,
                    openAiPrompt: "",
                    similarityThreshold: 0.45,
                    openAiHistory: 0,
                    chatMode: "query",
                    queryRefusalResponse: "No hay información relevante en los documentos para responder esta pregunta.");
            }

            try
            {
                var response = await _httpClient.PostAsync(endpoint, content);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();

                    try
                    {
                        var root = JsonSerializer.Deserialize<ChatResponse>(json, options);
                        var sources = root?.Sources ?? new List<SourceChunk>();

                        // Filtrado client-side en modo query:
                        // 1) Sin fuentes → rechazo
                        // 2) Score máximo < 0.55 → falso positivo (pregunta irrelevante que
                        //    casualmente tiene similitud baja con algún chunk del documento grande)
                        double maxScore = sources.Count > 0 ? sources.Max(s => s.Score) : 0;
                        if (isQueryMode && (sources.Count == 0 || maxScore < 0.55))
                        {
                            return new ChatMessage
                            {
                                Role = "assistant",
                                Content = "⚠️ No he encontrado información relevante en los documentos del workspace para responder esta pregunta.",
                                Sources = new List<SourceChunk>()
                            };
                        }

                        return new ChatMessage
                        {
                            Role = "assistant",
                            Content = root?.TextResponse ?? "La respuesta vino vacía.",
                            Sources = sources
                        };
                    }
                    catch (Exception ex)
                    {
                        return new ChatMessage { Role = "assistant", Content = $"Error al procesar la respuesta: {ex.Message}" };
                    }
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.Forbidden ||
                         response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    return new ChatMessage { Role = "assistant", Content = "Error: Acceso denegado. Revisa tu API Key en la configuración." };
                }

                return new ChatMessage { Role = "assistant", Content = $"Error HTTP: {response.StatusCode}" };
            }
            finally
            {
                // Restaurar todos los ajustes originales del workspace
                if (isQueryMode)
                    await UpdateWorkspaceQuerySettingsAsync(slug,
                        openAiPrompt: promptToRestore ?? "",
                        similarityThreshold: originalThreshold,
                        openAiHistory: originalHistory,
                        chatMode: originalChatMode,
                        queryRefusalResponse: originalRefusal);
            }
        }

        // Lee los ajustes actuales del workspace desde AnythingLLM
        private async Task<(string openAiPrompt, double similarityThreshold, int openAiHistory, string chatMode, string queryRefusalResponse)> GetWorkspaceSettingsAsync(string slug)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/v1/workspace/{slug}");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var root = JsonSerializer.Deserialize<WorkspaceResponse>(json, options);
                    var ws = root?.Workspace;
                    return (ws?.OpenAiPrompt, ws?.SimilarityThreshold ?? 0.25, ws?.OpenAiHistory ?? 20, ws?.ChatMode ?? "chat", ws?.QueryRefusalResponse);
                }
            }
            catch (Exception) { }
            return (null, 0.25, 20, "chat", null);
        }

        // Actualiza los ajustes del workspace (para modo query y restauración posterior)
        private async Task<bool> UpdateWorkspaceQuerySettingsAsync(string slug, string openAiPrompt, double similarityThreshold, int openAiHistory = 20, string chatMode = "chat", string queryRefusalResponse = null)
        {
            var payload = new
            {
                openAiPrompt = openAiPrompt,
                similarityThreshold = similarityThreshold,
                openAiHistory = openAiHistory,
                chatMode = chatMode,
                queryRefusalResponse = queryRefusalResponse
            };
            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseUrl}/api/v1/workspace/{slug}/update", content);
            return response.IsSuccessStatusCode;
        }

        // ── Helper classes para deserialización ─────────────────────────────────

        private class WorkspaceListResponse
        {
            [System.Text.Json.Serialization.JsonPropertyName("workspaces")]
            public List<Workspace> Workspaces { get; set; }
        }

        private class WorkspaceResponse
        {
            [System.Text.Json.Serialization.JsonPropertyName("workspace")]
            public Workspace Workspace { get; set; }
        }

        private class ChatResponse
        {
            [System.Text.Json.Serialization.JsonPropertyName("textResponse")]
            public string TextResponse { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("sources")]
            public List<SourceChunk> Sources { get; set; }
        }

        private class WorkspaceDocumentsResponse
        {
            [System.Text.Json.Serialization.JsonPropertyName("workspace")]
            public List<WorkspaceDocumentsData> Workspace { get; set; }
        }

        private class WorkspaceDocumentsData
        {
            [System.Text.Json.Serialization.JsonPropertyName("documents")]
            public List<WorkspaceDocDto> Documents { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("threads")]
            public List<ChatThread> Threads { get; set; }
        }

        // DTO específico para documentos del workspace (el campo 'id' es entero en este contexto)
        private class WorkspaceDocDto
        {
            [System.Text.Json.Serialization.JsonPropertyName("id")]
            public int Id { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("docId")]
            public string DocId { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("filename")]
            public string Filename { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("docpath")]
            public string DocPath { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("metadata")]
            public string MetadataJson { get; set; }

            public Document ToDocument()
            {
                string title = Filename;
                if (!string.IsNullOrEmpty(MetadataJson))
                {
                    try
                    {
                        var meta = System.Text.Json.JsonDocument.Parse(MetadataJson);
                        if (meta.RootElement.TryGetProperty("title", out var t))
                            title = t.GetString();
                    }
                    catch (Exception) { }
                }
                return new Document
                {
                    Id = DocId ?? Id.ToString(),
                    Title = title,
                    DocPath = DocPath,
                    Location = DocPath,
                    Filename = Filename,
                    MetadataJson = MetadataJson,
                };
            }
        }

        private class GlobalDocumentsTreeResponse
        {
            [System.Text.Json.Serialization.JsonPropertyName("localFiles")]
            public DocumentNode LocalFiles { get; set; }
        }

        private class DocumentNode
        {
            [System.Text.Json.Serialization.JsonPropertyName("id")]
            public string Id { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("name")]
            public string Name { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("title")]
            public string Title { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("type")]
            public string Type { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("docpath")]
            public string DocPath { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("items")]
            public List<DocumentNode> Items { get; set; }
        }

        private class UploadResponse
        {
            [System.Text.Json.Serialization.JsonPropertyName("success")]
            public bool Success { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("documents")]
            public List<Document> Documents { get; set; }
        }

        private class ChatHistoryResponse
        {
            [System.Text.Json.Serialization.JsonPropertyName("history")]
            public List<ChatHistoryItem> History { get; set; }
        }

        private class ChatHistoryItem
        {
            [System.Text.Json.Serialization.JsonPropertyName("role")]
            public string Role { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("content")]
            public string Content { get; set; }
        }
    }
}
