using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using CarbonTracker.Models;
using CarbonTracker.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SQLite;

namespace CarbonTracker.ViewModels;

public partial class EmissionsViewModel : ObservableObject
{
    private readonly IEmissionRepository _repository;
    private readonly EmissionCalculator _calculator;
    private readonly CsvImporter _importer;
    private readonly ReportWriter _reportWriter;
    private int _editingId;    // 0 means "a new record"

    public ObservableCollection<EmissionRecord> Records { get; } = [];
    public IReadOnlyList<EmissionFactor> Factors => _calculator.Factors;

    [ObservableProperty] private EmissionRecord? _selectedRecord;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private string _preview = "";
    [ObservableProperty] private string _errorMessage = "";
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string _importReport = "";
    [ObservableProperty] private string _reportMessage = "";
    [ObservableProperty] private string _reportPath = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    private string _csvPath = "";

    // The form. Entries hold text, so the ViewModel holds text too.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _invoiceNo = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _dateText = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private EmissionFactor? _selectedFactor;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _quantityText = "";

    public EmissionsViewModel(
        IEmissionRepository repository, EmissionCalculator calculator,
        CsvImporter importer, ReportWriter reportWriter)
    {
        _repository = repository;
        _calculator = calculator;
        _importer = importer;
        _reportWriter = reportWriter;
        New();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = "";
        try
        {
            var all = await _repository.GetAllAsync();

            Records.Clear();
            foreach (var record in all)
                Records.Add(record);

            double scope1 = all.Where(r => r.Scope == EmissionScope.Scope1).Sum(r => r.TonnesCo2e);
            double scope2 = all.Where(r => r.Scope == EmissionScope.Scope2).Sum(r => r.TonnesCo2e);
            StatusMessage = $"{all.Count} records   Scope 1: {scope1:F3} t   "
                          + $"Scope 2: {scope2:F3} t   Total: {scope1 + scope2:F3} t CO2e";
        }
        catch (SQLiteException ex)
        {
            ErrorMessage = "Could not open your records. Press Try again.";
            Debug.WriteLine(ex);    // the detail, for the developer
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void New()
    {
        _editingId = 0;
        SelectedRecord = null;
        InvoiceNo = "";
        DateText = $"{DateTime.Today:yyyy-MM-dd}";
        SelectedFactor = null;
        QuantityText = "";
        UpdatePreview();
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (SelectedFactor is null
            || !TryReadDate(out DateTime date)
            || !TryReadQuantity(out double quantity)) return;

        var record = new EmissionRecord
        {
            Id = _editingId,
            InvoiceNo = InvoiceNo.Trim(),
            InvoiceDate = date,
            Activity = SelectedFactor.Activity,
            Quantity = quantity
        };

        _calculator.Calculate(record);
        try
        {
            await _repository.SaveAsync(record);
        }
        catch (SQLiteException ex)
        {
            // The form keeps its values, so nothing the user typed is lost.
            ErrorMessage = "Could not save this record. Press Save again.";
            Debug.WriteLine(ex);
            return;
        }

        New();
        await LoadAsync();
    }

    private bool CanSave() =>
        !string.IsNullOrWhiteSpace(InvoiceNo)
        && SelectedFactor is not null
        && TryReadDate(out _)
        && TryReadQuantity(out _);

    [RelayCommand]
    private async Task DeleteAsync(EmissionRecord? record)
    {
        if (record is null) return;

        try
        {
            await _repository.DeleteAsync(record.Id);
        }
        catch (SQLiteException ex)
        {
            ErrorMessage = "Could not delete this record. Press Delete again.";
            Debug.WriteLine(ex);
            return;
        }

        if (_editingId == record.Id) New();
        await LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(CanImport))]
    private async Task ImportAsync()
    {
        ErrorMessage = "";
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
            return;
        }
        catch (SQLiteException ex)
        {
            ErrorMessage = "Could not save every record. Press Import again.";
            Debug.WriteLine(ex);
            return;
        }

        await LoadAsync();
    }

    private bool CanImport() => !string.IsNullOrWhiteSpace(CsvPath);

    private static string Describe(ImportResult result)
    {
        var sb = new StringBuilder();
        sb.Append($"{result.Records.Count} imported, {result.Problems.Count} skipped");

        foreach (string problem in result.Problems.Take(6))
            sb.Append($"\n  {problem}");
        if (result.Problems.Count > 6)
            sb.Append($"\n  and {result.Problems.Count - 6} more");

        return sb.ToString();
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

    // Tapping a row fills the form.
    partial void OnSelectedRecordChanged(EmissionRecord? value)
    {
        if (value is null) return;
        _editingId = value.Id;
        InvoiceNo = value.InvoiceNo;
        DateText = $"{value.InvoiceDate:yyyy-MM-dd}";
        SelectedFactor = _calculator.GetFactor(value.Activity);
        QuantityText = value.Quantity.ToString(CultureInfo.CurrentCulture);
    }

    partial void OnErrorMessageChanged(string value) => HasError = value != "";
    partial void OnSelectedFactorChanged(EmissionFactor? value) => UpdatePreview();
    partial void OnQuantityTextChanged(string value) => UpdatePreview();

    // Shows the calculation before it is saved.
    private void UpdatePreview()
    {
        if (SelectedFactor is null)
            Preview = "Choose an activity and enter a quantity.";
        else if (!TryReadQuantity(out double quantity))
            Preview = $"Enter the quantity in {SelectedFactor.Unit}, for example {12.5}.";
        else
            Preview = $"{quantity} {SelectedFactor.Unit} x {SelectedFactor.KgPerUnit} = "
                    + $"{quantity * SelectedFactor.KgPerUnit:F2} kg CO2e ({SelectedFactor.Scope})";
    }

    private bool TryReadDate(out DateTime date) =>
        DateTime.TryParse(DateText, out date);

    // Only a decimal separator is allowed. Otherwise a Turkish computer
    // would silently read "12.5" as 125.
    private bool TryReadQuantity(out double quantity) =>
        double.TryParse(QuantityText.Trim(), NumberStyles.AllowDecimalPoint,
            CultureInfo.CurrentCulture, out quantity)
        && quantity > 0;
}
