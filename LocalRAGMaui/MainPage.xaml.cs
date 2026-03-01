using LocalRAGMaui.Models;
using LocalRAGMaui.ViewModels;
using Microsoft.Maui.Controls;

namespace LocalRAGMaui;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _viewModel;

    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadWorkspacesCommand.Execute(null);
    }

    private async void OnEnterWorkspaceClicked(object sender, System.EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is Workspace workspace)
        {
            // Navegar a ChatPage
            await Navigation.PushAsync(new Views.ChatPage(workspace));
        }
    }

    private async void OnSettingsClicked(object sender, System.EventArgs e)
    {
        var settingsPage = Application.Current.MainPage.Handler.MauiContext.Services.GetService<Views.SettingsPage>();
        await Navigation.PushAsync(settingsPage);
    }
}
