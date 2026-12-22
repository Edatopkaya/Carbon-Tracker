using CarbonTracker.ViewModels;

namespace CarbonTracker;

public partial class MainPage : ContentPage
{
    private readonly EmissionsViewModel _viewModel;

    public MainPage(EmissionsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadCommand.Execute(null);
    }
}
