using System.Collections.Generic;
using System.Threading.Tasks;
using LocalRAGMaui.Models;

namespace LocalRAGMaui.Services
{
    public interface IAnythingLLMService
    {
        // Settings / Config
        void UpdateConfiguration(string baseUrl, string apiKey);

        // Workspaces
        Task<List<Workspace>> GetWorkspacesAsync();
        Task<Workspace> CreateWorkspaceAsync(string name);
        Task<bool> DeleteWorkspaceAsync(string slug);
        Task<bool> RenameWorkspaceAsync(string slug, string newName);

        // System Prompt
        Task<bool> UpdateSystemPromptAsync(string slug, string prompt);

        // Documents
        Task<List<Document>> GetGlobalDocumentsAsync();
        Task<List<Document>> GetWorkspaceDocumentsAsync(string slug);
        Task<string> UploadDocumentAsync(string filePath);
        Task<string> UploadLinkAsync(string url);
        Task<bool> RemoveDocumentFromWorkspaceAsync(string slug, string docLocation);
        Task<bool> UpdateEmbeddingsAsync(string slug, string docLocation);

        // Chat / Query
        Task<List<ChatThread>> GetWorkspaceThreadsAsync(string slug);
        Task<string> CreateThreadAsync(string slug);
        Task<bool> DeleteThreadAsync(string slug, string threadSlug);
        Task<List<ChatMessage>> GetThreadHistoryAsync(string slug, string threadSlug);
        Task<ChatMessage> SendThreadChatAsync(string slug, string threadSlug, string message, string mode, string originalSystemPrompt = null);
    }
}
