using SeiveIT.ViewModels;

namespace SeiveIT.Views;

public partial class ProjectCardListView : ContentView
{
    readonly ProjectCardListViewModel _viewModel = new();

    public ProjectCardListView()
    {
        InitializeComponent();
        BindingContext = _viewModel;
        _viewModel.PageChanged += (_, _) => _ = Scroller.ScrollToAsync(0, 0, false);
    }

    public Task Refresh() => _viewModel.LoadAsync();
}
