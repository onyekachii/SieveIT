using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Views;
using SeiveIT.ViewModels;
using SeiveIT.Views.popups;
using System;

namespace SeiveIT.Views;

[QueryProperty(nameof(ProjectId), "id")]
public partial class ProjectPage : ContentPage
{
    public long ProjectId { get; set; }
    public ProjectPage()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        OutcropContainer.Refresh(ProjectId);
    }

    // Also refresh when returning to this page (for example after adding an outcrop), so the list
    // is never one visit behind.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        OutcropContainer.Refresh(ProjectId);
    }

    public void displayPopup(object sender, EventArgs e) => this.ShowPopup(new AddOutcropPopup(ProjectId));
}