using Screens.Maui.Models;
using Screens.Maui.Platforms.MacCatalyst.Services;
using Screens.Maui.Services;

namespace Screens.Maui;

public static class MauiProgram
{
	public static CaptureResult? InitialCaptureResult { get; private set; }

	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		
		var screenCaptureService = new MacCatalystScreenCaptureService();
		InitialCaptureResult = PerformInitialCapture(screenCaptureService);
		
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddSingleton<MainPage>();
		builder.Services.AddSingleton<IScreenCaptureService, MacCatalystScreenCaptureService>();
		builder.Services.AddSingleton<IClipboardImageService, MacCatalystClipboardImageService>();
		builder.Services.AddSingleton<IFileSaveService, MacCatalystFileSaveService>();
		builder.Services.AddSingleton<IEditorSnapshotService, MacCatalystEditorSnapshotService>();
		return builder.Build();
	}

	private static CaptureResult? PerformInitialCapture(IScreenCaptureService screenCaptureService)
	{
		try
		{
			var captureTask = Task.Run(async () => await screenCaptureService.CaptureAreaAsync(CancellationToken.None));
			return captureTask.GetAwaiter().GetResult();
		}
		catch
		{
			return null;
		}
	}
}
