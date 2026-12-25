using CommunityToolkit.Maui.Views;
using SeiveIT.Controls;
using SeiveIT.Entities;
using SeiveIT.ViewModels;

namespace SeiveIT.Views.popups;

public partial class AddOutcropPopup : Popup
{
	public AddOutcropPopup(long projectid, Outcrop? existing = null)
	{
		InitializeComponent();
        Size = Sizing.Popup(420, 480);
        var viewModel = new AddOutcropPopupViewModel(projectid, async () => await ClosePopup(), existing);
        BindingContext = viewModel;
        Closed += (_, _) => viewModel.StopLocating();

    }
    async Task ClosePopup()
    {
        await CloseAsync();
    }
}