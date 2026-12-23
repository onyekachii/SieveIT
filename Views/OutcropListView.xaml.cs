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
            ((OutcropListView)bindable).Refresh(projectId);
    }

    /// <summary>
    /// Reloads the outcrops of a project from the database and binds them to this view.
    /// Call it whenever the page is shown, so outcrops added since the last visit appear.
    /// </summary>
    public void Refresh(long projectId)
    {
        if (projectId <= 0)
            return;
        BindingContext = new OutcropListViewModel { ProjectId = projectId };
    }
}
