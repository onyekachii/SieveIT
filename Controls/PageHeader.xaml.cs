namespace SeiveIT.Controls;

public partial class PageHeader : ContentView
{
    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(PageHeader), string.Empty);

    public static readonly BindableProperty ShowBackProperty =
        BindableProperty.Create(nameof(ShowBack), typeof(bool), typeof(PageHeader), true);

    public static readonly BindableProperty ActionTextProperty =
        BindableProperty.Create(nameof(ActionText), typeof(string), typeof(PageHeader), null,
            propertyChanged: (b, _, value) =>
            {
                var button = ((PageHeader)b).ActionButton;
                button.Text = (string?)value;
                button.IsVisible = !string.IsNullOrEmpty((string?)value);
            });

    public event EventHandler? ActionClicked;

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public bool ShowBack
    {
        get => (bool)GetValue(ShowBackProperty);
        set => SetValue(ShowBackProperty, value);
    }

    public string? ActionText
    {
        get => (string?)GetValue(ActionTextProperty);
        set => SetValue(ActionTextProperty, value);
    }

    public PageHeader()
    {
        InitializeComponent();
    }

    async void OnBackClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("..");

    void OnActionClicked(object? sender, EventArgs e) => ActionClicked?.Invoke(this, e);
}
