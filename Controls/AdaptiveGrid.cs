namespace SeiveIT.Controls
{
    public class AdaptiveGrid : Grid
    {
        public static readonly BindableProperty IsCompactProperty =
            BindableProperty.Create(nameof(IsCompact), typeof(bool), typeof(AdaptiveGrid),
                DeviceInfo.Idiom == DeviceIdiom.Phone,
                propertyChanged: (b, _, _) => ((AdaptiveGrid)b).ApplyColumns());

        public static readonly BindableProperty WideColumnsProperty =
            BindableProperty.Create(nameof(WideColumns), typeof(string), typeof(AdaptiveGrid), null,
                propertyChanged: (b, _, _) => ((AdaptiveGrid)b).ApplyColumns());

        public static readonly BindableProperty CompactColumnsProperty =
            BindableProperty.Create(nameof(CompactColumns), typeof(string), typeof(AdaptiveGrid), null,
                propertyChanged: (b, _, _) => ((AdaptiveGrid)b).ApplyColumns());

        public bool IsCompact
        {
            get => (bool)GetValue(IsCompactProperty);
            private set => SetValue(IsCompactProperty, value);
        }

        public string? WideColumns
        {
            get => (string?)GetValue(WideColumnsProperty);
            set => SetValue(WideColumnsProperty, value);
        }

        public string? CompactColumns
        {
            get => (string?)GetValue(CompactColumnsProperty);
            set => SetValue(CompactColumnsProperty, value);
        }

        protected override void OnSizeAllocated(double width, double height)
        {
            base.OnSizeAllocated(width, height);
            if (width > 0 && IsCompact != width < Sizing.CompactWidth)
                Dispatcher.Dispatch(() => IsCompact = Width < Sizing.CompactWidth);
        }

        void ApplyColumns()
        {
            var columns = IsCompact ? CompactColumns : WideColumns;
            if (columns is not null)
                ColumnDefinitions = Sizing.Columns(columns);
        }
    }
}
