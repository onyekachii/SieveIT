using CommunityToolkit.Maui.Views;
using SeiveIT.Controls;
using SeiveIT.Entities;
using SeiveIT.Services.Interface;
using SeiveIT.ViewModels;

namespace SeiveIT.Views.popups;

public partial class AddprojectPopup : Popup
{
    IServiceManager _serviceManager;

    public AddprojectPopup(IServiceManager sm, Project? existing = null)
	{
        InitializeComponent();
        Size = Sizing.Popup(480, 530);
        BindingContext = new AddprojectPopupViewModel(async () => await ClosePopup(), sm, existing);
    }

    async Task ClosePopup()
    {
        await CloseAsync();
    }
}