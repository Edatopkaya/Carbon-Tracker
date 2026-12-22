using System.Collections.ObjectModel;
using System.Globalization;
using CarbonTracker.Models;
using CarbonTracker.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CarbonTracker.ViewModels;

public partial class EmissionsViewModel : ObservableObject
{
    private readonly IEmissionRepository _repository;
    private readonly EmissionCalculator _calculator;
    private int _editingId;    // 0 means "a new record"

    public ObservableCollection<EmissionRecord> Records { get; } = [];
    public IReadOnlyList<EmissionFactor> Factors => _calculator.Factors;

    [ObservableProperty] private EmissionRecord? _selectedRecord;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private string _preview = "";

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

    public EmissionsViewModel(IEmissionRepository repository, EmissionCalculator calculator)
    {
        _repository = repository;
        _calculator = calculator;
        New();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var all = await _repository.GetAllAsync();

            Records.Clear();
            foreach (var record in all)
                Records.Add(record);

            StatusMessage = $"{all.Count} records, total {all.Sum(r => r.TonnesCo2e):F3} t CO2e";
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
        await _repository.SaveAsync(record);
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
        await _repository.DeleteAsync(record.Id);
        if (_editingId == record.Id) New();
        await LoadAsync();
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
