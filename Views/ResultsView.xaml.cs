using SeiveIT.ViewModels;

namespace SeiveIT.Views;

public partial class ResultsView : ContentView
{
    public ResultsView(RawDataListViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
