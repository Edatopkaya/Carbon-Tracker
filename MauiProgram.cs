using CarbonTracker.Models;
using CarbonTracker.Services;
using CarbonTracker.ViewModels;
using Microsoft.Extensions.Logging;

namespace CarbonTracker;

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

		builder.Services.AddSingleton<IEmissionRepository, InMemoryEmissionRepository>();
		builder.Services.AddSingleton<EmissionCalculator>();
		builder.Services.AddSingleton<EmissionsViewModel>();
		builder.Services.AddSingleton<MainPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
