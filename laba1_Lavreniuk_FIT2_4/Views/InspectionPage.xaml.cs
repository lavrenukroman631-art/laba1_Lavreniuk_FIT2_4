using laba1_Lavreniuk_FIT2_4.ViewModels;

namespace laba1_Lavreniuk_FIT2_4.Views;

public partial class InspectionPage : ContentPage
{
    private readonly InspectionViewModel _viewModel;

    public InspectionPage(InspectionViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.StartAccelerometer();
    }

    protected override void OnDisappearing()
    {
        _viewModel.StopAccelerometer();
        base.OnDisappearing();
    }
}