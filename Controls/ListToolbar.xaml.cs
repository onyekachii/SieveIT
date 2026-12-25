namespace SeiveIT.Controls;

public partial class ListToolbar : ContentView
{
    public static readonly BindableProperty PlaceholderProperty =
        BindableProperty.Create(nameof(Placeholder), typeof(string), typeof(ListToolbar), "Search");

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public ListToolbar()
    {
        InitializeComponent();
    }
}
