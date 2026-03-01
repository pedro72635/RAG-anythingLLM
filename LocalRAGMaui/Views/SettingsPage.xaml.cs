using LocalRAGMaui.ViewModels;
using Microsoft.Maui.Controls;

namespace LocalRAGMaui.Views;

public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _viewModel;

    public SettingsPage()
    {
        InitializeComponent();
        
        // Resolviendo el ViewModel inyectado en MauiProgram.cs
        _viewModel = Application.Current.MainPage.Handler.MauiContext.Services.GetService<SettingsViewModel>();
        
        BindingContext = _viewModel;
    }
}
