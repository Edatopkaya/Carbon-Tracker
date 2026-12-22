using System.Collections.ObjectModel;
using System.Diagnostics;
using CarbonTracker.Models;
using CarbonTracker.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SQLite;

namespace CarbonTracker.ViewModels;

// The Report page: totals on the screen, and the report file.
public partial class ReportViewModel : ObservableObject
{
    private readonly IEmissionRepository _repository;
    private readonly ReportWriter _reportWriter;

    public ObservableCollection<ActivityTotal> Totals { get; } = [];

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private double _scope1Tonnes;
    [ObservableProperty] private double _scope2Tonnes;
    [ObservableProperty] private double _totalTonnes;
    [ObservableProperty] private string _reportMessage = "";
    [ObservableProperty] private string _reportPath = "";
    [ObservableProperty] private string _errorMessage = "";
    [ObservableProperty] private bool _hasError;

    public ReportViewModel(IEmissionRepository repository, ReportWriter reportWriter)
    {
        _repository = repository;
        _reportWriter = reportWriter;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = "";
        ReportMessage = "";    // an older report may no longer match the records
        ReportPath = "";
        try
        {
            var all = await _repository.GetAllAsync();
            double total = all.Sum(r => r.TonnesCo2e);

            TotalTonnes = total;
            Scope1Tonnes = all.Where(r => r.Scope == EmissionScope.Scope1).Sum(r => r.TonnesCo2e);
            Scope2Tonnes = all.Where(r => r.Scope == EmissionScope.Scope2).Sum(r => r.TonnesCo2e);

            var totals = all
                .GroupBy(r => r.Activity)
                .Select(g => new ActivityTotal(
                    g.Key,
                    g.First().Scope,
                    g.Sum(r => r.TonnesCo2e),
                    100 * g.Sum(r => r.TonnesCo2e) / total))
                .OrderByDescending(t => t.Tonnes);

            Totals.Clear();
            foreach (var row in totals)
                Totals.Add(row);
        }
        catch (SQLiteException ex)
        {
            ErrorMessage = "Could not open your records. Press Try again.";
            Debug.WriteLine(ex);
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task CreateReportAsync()
    {
        ErrorMessage = "";
        ReportPath = "";
        ReportMessage = "";
        try
        {
            var all = await _repository.GetAllAsync();
            if (all.Count == 0)
            {
                ReportMessage = "There is nothing to report yet. Add a record first.";
                return;
            }

            ReportPath = await _reportWriter.SaveAsync(all);
            ReportMessage = $"Report created with {all.Count} records. The file is here:";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ReportMessage = "Could not write the report. Check the free disk space and try again.";
            Debug.WriteLine(ex);
        }
        catch (SQLiteException ex)
        {
            ErrorMessage = "Could not open your records. Press Try again.";
            Debug.WriteLine(ex);
        }
    }

    partial void OnErrorMessageChanged(string value) => HasError = value != "";
}
