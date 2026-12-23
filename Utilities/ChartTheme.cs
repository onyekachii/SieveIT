using OxyPlot;
using SeiveIT.Controls;

namespace SeiveIT.Utilities
{
    public static class ChartTheme
    {
        public static OxyColor Curve => Token("Primary");
        public static OxyColor Point => Token("Accent");

        public static void Apply(PlotModel model)
        {
            var text = Token("Text");
            var muted = Token("TextMuted");
            var surface = Token("Surface");
            var border = Token("BorderStrong");
            var grid = Token("Border");

            model.Background = surface;
            model.PlotAreaBackground = surface;
            model.PlotAreaBorderColor = border;
            model.TextColor = text;
            model.TitleColor = text;
            model.TitleFontSize = Sizing.Dp(16);
            model.DefaultFontSize = Sizing.Dp(12);

            foreach (var axis in model.Axes)
            {
                axis.TextColor = muted;
                axis.TitleColor = text;
                axis.AxislineColor = border;
                axis.TicklineColor = border;
                axis.MinorTicklineColor = border;
                axis.MajorGridlineColor = grid;
                axis.MinorGridlineColor = OxyColor.FromAColor(110, grid);
            }
        }

        static OxyColor Token(string key)
        {
            var color = (Color)Application.Current!.Resources[key];
            color.ToRgb(out var r, out var g, out var b);
            return OxyColor.FromRgb(r, g, b);
        }
    }
}
