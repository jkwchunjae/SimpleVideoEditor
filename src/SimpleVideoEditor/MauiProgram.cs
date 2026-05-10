using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Storage;
using Microsoft.Extensions.Logging;
using SimpleVideoEditor.Video;

#if ANDROID
using SimpleVideoEditor.Platforms.Android;
#endif

namespace SimpleVideoEditor;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiCommunityToolkit()
			.UseMauiCommunityToolkitMediaElement()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddSingleton<FfmpegExportPlanner>();
		builder.Services.AddSingleton<IVideoExportService, FfmpegVideoExportService>();
		builder.Services.AddSingleton<IFileSaver>(FileSaver.Default);
		builder.Services.AddSingleton<EditorViewModel>();
		builder.Services.AddSingleton<MainPage>();

#if ANDROID
		builder.Services.AddSingleton<IFfmpegExecutor, AndroidFfmpegExecutor>();
		builder.Services.AddSingleton<IVideoProbeService, AndroidVideoProbeService>();
#else
		builder.Services.AddSingleton<IFfmpegExecutor, DesktopFfmpegExecutor>();
		builder.Services.AddSingleton<IVideoProbeService, FfmpegVideoProbeService>();
#endif

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
