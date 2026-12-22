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

		string databasePath = Path.Combine(
			FileSystem.AppDataDirectory, "emissions.db3");

		builder.Services.AddSingleton<IEmissionRepository>(
			_ => new SqliteEmissionRepository(databasePath));
		builder.Services.AddSingleton<EmissionCalculator>();
		builder.Services.AddSingleton<CsvImporter>();
		builder.Services.AddSingleton<ReportWriter>(
			_ => new ReportWriter(FileSystem.AppDataDirectory));

		// one ViewModel and one page for each tab
		builder.Services.AddSingleton<EmissionsViewModel>();
		builder.Services.AddSingleton<ImportViewModel>();
		builder.Services.AddSingleton<ReportViewModel>();
		builder.Services.AddSingleton<MainPage>();
		builder.Services.AddSingleton<ImportPage>();
		builder.Services.AddSingleton<ReportPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
