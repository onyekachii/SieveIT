namespace SeiveIT.Controls
{
    public class TabStrip : ContentView
    {
        readonly List<(Button Button, BoxView Marker, View Content)> _tabs = [];
        readonly Grid _strip = new();

        public TabStrip()
        {
            var line = new BoxView();
            line.SetDynamicResource(StyleProperty, "RowLine");
            var root = new Grid();
            root.SetDynamicResource(BackgroundColorProperty, "Surface");
            root.Add(line);
            root.Add(_strip);
            Content = root;
        }

        public void Add(string title, View content)
        {
            var button = new Button { Text = title };
            button.SetDynamicResource(StyleProperty, "QuietButton");
            button.Clicked += (_, _) => Select(content);

            var marker = new BoxView
            {
                HeightRequest = Sizing.Dp(3),
                VerticalOptions = LayoutOptions.End,
                InputTransparent = true
            };
            marker.SetDynamicResource(BoxView.ColorProperty, "Primary");

            _strip.ColumnDefinitions.Add(new ColumnDefinition(
                DeviceInfo.Idiom == DeviceIdiom.Phone ? GridLength.Star : new GridLength(Sizing.Dp(140))));
            _strip.Add(button, _tabs.Count);
            _strip.Add(marker, _tabs.Count);
            _tabs.Add((button, marker, content));
            Select(_tabs[0].Content);
        }

        public void Select(View content)
        {
            foreach (var tab in _tabs)
            {
                var selected = tab.Content == content;
                if (!selected)
                    ReleaseKeyboard(tab.Content);
                tab.Content.IsVisible = selected;
                tab.Marker.IsVisible = selected;
                tab.Button.SetDynamicResource(Button.TextColorProperty, selected ? "Primary" : "TextMuted");
                SemanticProperties.SetDescription(tab.Button, selected ? $"{tab.Button.Text}, selected tab" : $"{tab.Button.Text}, tab");
            }
        }

        static void ReleaseKeyboard(View content) =>
            content.GetVisualTreeDescendants().OfType<Entry>().FirstOrDefault(e => e.IsFocused)?.Unfocus();
    }
}
