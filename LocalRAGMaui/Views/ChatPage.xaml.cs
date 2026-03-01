using System.Globalization;
using LocalRAGMaui.Models;
using LocalRAGMaui.ViewModels;
using Microsoft.Maui.Controls;

namespace LocalRAGMaui.Views;

public partial class ChatPage : ContentPage
{
    private readonly ChatViewModel _viewModel;

    public ChatPage(Workspace workspace)
    {
        InitializeComponent();
        
        // Resolviendo el ViewModel inyectado en MauiProgram.cs
        _viewModel = Application.Current.MainPage.Handler.MauiContext.Services.GetService<ChatViewModel>();
        
        BindingContext = _viewModel;
        _viewModel.Initialize(workspace);
    }
}

public class BoolToAlignmentConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isUser && isUser)
            return LayoutOptions.End;
        return LayoutOptions.Start;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class RoleToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isUser && isUser)
            return Color.FromArgb("#2B5876"); // Azul oscuro/cobalto para usuario 
        return Color.FromArgb("#1E222D");     // Azul ultra-oscuro para asistente
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
