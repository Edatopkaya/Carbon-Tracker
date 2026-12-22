using System.Diagnostics;
using System.Text;
using CarbonTracker.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SQLite;

namespace CarbonTracker.ViewModels;

// The Import page: reads an accounting CSV file into the database.
public partial class ImportViewModel : ObservableObject
{
    private readonly IEmissionRepository _repository;
    private readonly CsvImporter _importer;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    private string _csvPath = "";

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _importReport = "";

    public ImportViewModel(IEmissionRepository repository, CsvImporter importer)
    {
        _repository = repository;
        _importer = importer;
    }

    [RelayCommand(CanExecute = nameof(CanImport))]
    private async Task ImportAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ImportReport = "";
        try
        {
            // Windows "Copy as path" puts quotes around the path.
            string[] lines = await File.ReadAllLinesAsync(CsvPath.Trim().Trim('"'));

            var existing = await _repository.GetAllAsync();
            ImportResult result = _importer.Parse(lines, existing);

            foreach (var record in result.Records)
                await _repository.SaveAsync(record);

            ImportReport = Describe(result);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ImportReport = "Could not read that file. Check the path, and close the file in Excel.";
            Debug.WriteLine(ex);
        }
        catch (SQLiteException ex)
        {
            // Pressing Import again is safe: saved records are skipped.
            ImportReport = "Could not save every record. Press Import again.";
            Debug.WriteLine(ex);
        }
        finally { IsBusy = false; }
    }

    private bool CanImport() => !string.IsNullOrWhiteSpace(CsvPath);

    private static string Describe(ImportResult result)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{result.Records.Count} imported, {result.Problems.Count} skipped");

        foreach (string problem in result.Problems)
            sb.AppendLine($"  {problem}");

        return sb.ToString();
    }
}
