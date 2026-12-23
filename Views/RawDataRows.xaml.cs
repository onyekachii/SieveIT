using SeiveIT.Controls;
using SeiveIT.ViewModels;

namespace SeiveIT.Views;

public partial class RawDataRows : ContentView
{
	public RawDataRows()
	{
		InitializeComponent();
		BindingContext = new RawDataViewModel();
    }

    public void SetPosition(bool alternate, double largest)
    {
        Row.SetDynamicResource(BackgroundColorProperty, alternate ? "TableZebra" : "Surface");
        var share = BindingContext is RawDataViewModel row && largest > 0 ? row.IndWeight / largest : 0;
        AbsoluteLayout.SetLayoutBounds(Bar, new Rect(0, 0.5, share, Sizing.Dp(16)));
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        var entry = (Entry)sender;
        if (entry.Parent is not FieldFrame cell)
            return;
        var isNumber = double.TryParse(entry.Text, out var value);
        cell.IsInvalid = !string.IsNullOrEmpty(entry.Text) && (!isNumber || (cell == WeightCell && value < 0));
        //entry.Text = e.OldTextValue;
        // disable buttons and highlight entry red
    }
}