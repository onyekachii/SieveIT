using CommunityToolkit.Maui.Views;
using SeiveIT.Controls;
using SeiveIT.ViewModels;

namespace SeiveIT.Views.popups;

public partial class AddOutcropPopup : Popup
{
	public AddOutcropPopup(long projectid)
	{
		InitializeComponent();
        Size = Sizing.Popup(420, 330);
        BindingContext = new AddOutcropPopupViewModel(projectid, async () => await ClosePopup());

    }
    async Task ClosePopup()
    {
        await CloseAsync();
    }
}