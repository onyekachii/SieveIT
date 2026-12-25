using SeiveIT.Utilities;
using SeiveIT.ViewModels;

namespace SeiveIT.Views;

public partial class RawDataListView : ContentView
{
    readonly RawDataListViewModel _viewModel;

    public RawDataListView(long projectId, long outcropId)
	{
        InitializeComponent();
        _viewModel = new RawDataListViewModel(projectId, outcropId);
        BindingContext = _viewModel;
        _viewModel.Rows.CollectionChanged += (_, _) => UpdateRows();
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(RawDataListViewModel.PlotModeler2))
                UpdateRows();
        };
        UpdateRows();
    }

    public SieveResult? RunForExport() => _viewModel.RunForExport();

    void UpdateRows()
    {
        var largest = _viewModel.Rows.Select(r => r.IndWeight).DefaultIfEmpty(0).Max();
        int index = 0;
        foreach (var row in RowsHost.Children.OfType<RawDataRows>())
            row.SetPosition(index++ % 2 == 1, largest);
    }
}
