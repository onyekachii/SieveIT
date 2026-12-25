using SeiveIT.ViewModels;

namespace SeiveIT.Views;

public partial class OutcropListView : ContentView
{
    public static readonly BindableProperty ProjectIdProperty =
      BindableProperty.Create(
          nameof(ProjectId),
          typeof(long),
          typeof(OutcropListView),
          default(long),
          propertyChanged: OnProjectIdChanged);

    public long ProjectId
    {
        get => (long)GetValue(ProjectIdProperty);
        set => SetValue(ProjectIdProperty, value);
    }
    public OutcropListView()
    {
        InitializeComponent();
    }

    private static void OnProjectIdChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (newValue is long projectId)
            _ = ((OutcropListView)bindable).Refresh(projectId);
    }

    OutcropListViewModel? _viewModel;
    long _loadedProjectId;

    public Task Refresh(long projectId)
    {
        if (projectId <= 0)
            return Task.CompletedTask;
        if (_viewModel is null || _loadedProjectId != projectId)
        {
            _loadedProjectId = projectId;
            BindingContext = _viewModel = new OutcropListViewModel(projectId);
            _viewModel.PageChanged += (_, _) => _ = Scroller.ScrollToAsync(0, 0, false);
        }
        return _viewModel.LoadAsync();
    }
}
