using Microsoft.Extensions.Logging;

namespace LocalRAGMaui;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		// Registrar Servicios
		builder.Services.AddSingleton<LocalRAGMaui.Services.IAnythingLLMService, LocalRAGMaui.Services.AnythingLLMService>();

		// Registrar ViewModels y Vistas
		builder.Services.AddTransient<LocalRAGMaui.ViewModels.MainViewModel>();
		builder.Services.AddTransient<MainPage>();
		
		builder.Services.AddTransient<LocalRAGMaui.ViewModels.ChatViewModel>();
		builder.Services.AddTransient<LocalRAGMaui.ViewModels.SettingsViewModel>();
		builder.Services.AddTransient<LocalRAGMaui.Views.SettingsPage>();

		return builder.Build();
	}
}
