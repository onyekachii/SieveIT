namespace SeiveIT.Controls
{
    public class ResultSummary : ContentView
    {
        public static readonly BindableProperty TitleProperty =
            BindableProperty.Create(nameof(Title), typeof(string), typeof(ResultSummary), string.Empty,
                propertyChanged: (b, _, _) => ((ResultSummary)b).Build());

        public static readonly BindableProperty TextProperty =
            BindableProperty.Create(nameof(Text), typeof(string), typeof(ResultSummary), null,
                propertyChanged: (b, _, _) => ((ResultSummary)b).Build());

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public string? Text
        {
            get => (string?)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        void Build()
        {
            var stack = new VerticalStackLayout { Spacing = Sizing.Dp(8) };
            stack.Add(Styled(Title, "SectionTitle"));
            Content = stack;

            if (string.IsNullOrWhiteSpace(Text))
                return;

            if (!Text.Contains('\n'))
            {
                stack.Add(Marked("Warning", Styled(Text, "Notice")));
                return;
            }

            var sections = Text.Split("\n\n", 2);
            var values = sections[0]
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split(": ", 2))
                .Where(pair => pair.Length == 2)
                .ToList();

            var rows = new VerticalStackLayout();
            foreach (var pair in values.Where(p => !IsPercentile(p[0])))
                rows.Add(ValueRow(pair[0], pair[1]));

            var percentiles = values.Where(p => IsPercentile(p[0])).ToList();
            var grid = new Grid { ColumnSpacing = Sizing.Dp(24), ColumnDefinitions = Sizing.Columns("*,*") };
            for (int i = 0; i < percentiles.Count; i++)
            {
                if (i % 2 == 0)
                    grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                grid.Add(ValueRow(percentiles[i][0], percentiles[i][1]), i % 2, i / 2);
            }
            rows.Add(grid);
            stack.Add(rows);

            if (sections.Length < 2)
                return;

            var conclusion = new VerticalStackLayout { Spacing = Sizing.Dp(2) };
            var lines = sections[1].Split('\n', 2);
            conclusion.Add(Styled(lines[0].Trim(), "Muted"));
            if (lines.Length == 2)
                conclusion.Add(Styled(lines[1].Trim(), "CellText", LineBreakMode.WordWrap));
            stack.Add(Marked("Primary", conclusion));
        }

        static bool IsPercentile(string name) =>
            name.Length > 1 && name[0] is 'D' or 'φ' && char.IsDigit(name[1]);

        static Grid ValueRow(string name, string value)
        {
            var row = new Grid
            {
                ColumnDefinitions = Sizing.Columns("*,1"),
                ColumnSpacing = Sizing.Dp(8),
                MinimumHeightRequest = Sizing.Dp(28)
            };
            row.ColumnDefinitions[1].Width = GridLength.Auto;
            row.Add(Styled(name, "Muted"));
            row.Add(Styled(value, "ResultValue"), 1);
            var line = new BoxView();
            line.SetDynamicResource(StyleProperty, "RowLine");
            row.Add(line);
            row.SetColumnSpan(line, 2);
            return row;
        }

        static Grid Marked(string token, View content)
        {
            var bar = new BoxView();
            bar.SetDynamicResource(BoxView.ColorProperty, token);
            var grid = new Grid { ColumnDefinitions = Sizing.Columns("4,*"), ColumnSpacing = Sizing.Dp(10) };
            grid.Add(bar);
            grid.Add(content, 1);
            return grid;
        }

        static Label Styled(string text, string style, LineBreakMode? wrap = null)
        {
            var label = new Label { Text = text };
            label.SetDynamicResource(StyleProperty, style);
            if (wrap is not null)
                label.LineBreakMode = wrap.Value;
            return label;
        }
    }
}
