namespace SeiveIT.Controls
{
    public class FieldFrame : Grid
    {
        public static readonly BindableProperty IsInvalidProperty =
            BindableProperty.Create(nameof(IsInvalid), typeof(bool), typeof(FieldFrame), false,
                propertyChanged: (b, _, _) => ((FieldFrame)b).UpdateRing());

        readonly Border _ring = new() { StrokeThickness = 2, InputTransparent = true, ZIndex = 1, IsVisible = false };
        readonly BoxView _line = new() { HeightRequest = 1, VerticalOptions = LayoutOptions.End, InputTransparent = true };
        bool _isActive;

        public bool IsInvalid
        {
            get => (bool)GetValue(IsInvalidProperty);
            set => SetValue(IsInvalidProperty, value);
        }

        public FieldFrame()
        {
            SetDynamicResource(BackgroundColorProperty, "Editable");
            _line.SetDynamicResource(BoxView.ColorProperty, "BorderStrong");
            Children.Add(_line);
            Children.Add(_ring);
        }

        protected override void OnChildAdded(Element child)
        {
            base.OnChildAdded(child);
            if (child is InputView or DatePicker or Picker)
            {
                var input = (VisualElement)child;
                input.Focused += (_, _) => SetActive(true);
                input.Unfocused += (_, _) => SetActive(false);
            }
        }

        void SetActive(bool value)
        {
            _isActive = value;
            UpdateRing();
        }

        void UpdateRing()
        {
            _ring.IsVisible = _isActive || IsInvalid;
            _ring.SetDynamicResource(Border.StrokeProperty, IsInvalid ? "Error" : "Primary");
        }
    }
}
