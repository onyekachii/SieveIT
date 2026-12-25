namespace SeiveIT.Controls
{
    public class DetailsPanel : ContentView
    {
        readonly Button _toggle;
        readonly VerticalStackLayout _body;
        bool _isExpanded;

        public event EventHandler? EditClicked;
        public event EventHandler? ExportClicked;
        public event EventHandler? DeleteClicked;

        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                _isExpanded = value;
                _body.IsVisible = value;
                _toggle.Text = value ? "Hide details" : "Show details";
            }
        }

        public DetailsPanel()
        {
            _toggle = ActionButton("Show details", "QuietButton", () => IsExpanded = !IsExpanded);
            _body = new VerticalStackLayout
            {
                IsVisible = false,
                Spacing = Sizing.Dp(8),
                Padding = Sizing.Inset("8,4,8,8")
            };

            var actions = new HorizontalStackLayout { Spacing = Sizing.Dp(4) };
            actions.Add(_toggle);
            actions.Add(ActionButton("Edit", "QuietButton", () => EditClicked?.Invoke(this, EventArgs.Empty)));
            actions.Add(ActionButton("Export", "QuietButton", () => ExportClicked?.Invoke(this, EventArgs.Empty)));
            actions.Add(ActionButton("Delete", "QuietDangerButton", () => DeleteClicked?.Invoke(this, EventArgs.Empty)));

            var stack = new VerticalStackLayout { Padding = Sizing.Inset("8,4") };
            stack.Add(actions);
            stack.Add(_body);

            var line = new BoxView();
            line.SetDynamicResource(StyleProperty, "RowLine");
            var root = new Grid();
            root.SetDynamicResource(BackgroundColorProperty, "Surface");
            root.Add(stack);
            root.Add(line);
            Content = root;
        }

        public void Show(IReadOnlyList<(string Name, string? Value)> values, string? notes = null)
        {
            _body.Clear();
            int columns = DeviceInfo.Idiom == DeviceIdiom.Phone ? 2 : 4;
            var grid = new Grid { ColumnSpacing = Sizing.Dp(16), RowSpacing = Sizing.Dp(8) };
            for (int i = 0; i < columns; i++)
                grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            for (int i = 0; i < values.Count; i++)
            {
                if (i % columns == 0)
                    grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                grid.Add(Field(values[i].Name, values[i].Value), i % columns, i / columns);
            }
            _body.Add(grid);
            if (!string.IsNullOrWhiteSpace(notes))
                _body.Add(Field("Notes", notes));
        }

        static VerticalStackLayout Field(string name, string? value)
        {
            var caption = new Label { Text = name };
            caption.SetDynamicResource(StyleProperty, "FieldLabel");
            var text = new Label { Text = string.IsNullOrWhiteSpace(value) ? "Not set" : value };
            text.SetDynamicResource(StyleProperty, "Muted");
            var field = new VerticalStackLayout();
            field.Add(caption);
            field.Add(text);
            return field;
        }

        static Button ActionButton(string text, string style, Action action)
        {
            var button = new Button { Text = text };
            button.SetDynamicResource(StyleProperty, style);
            button.Clicked += (_, _) => action();
            return button;
        }
    }
}
