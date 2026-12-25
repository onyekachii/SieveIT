using CommunityToolkit.Maui.Views;
using SeiveIT.Entities;
using SeiveIT.Services.Export;
using SeiveIT.Utilities;
using SeiveIT.Views.popups;

namespace SeiveIT.Views;

[QueryProperty(nameof(ProjectId), "id")]
public partial class ProjectPage : ContentPage
{
    Project? _project;

    public long ProjectId { get; set; }
    public ProjectPage()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        _ = Reload();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = Reload();
    }

    async Task Reload()
    {
        if (ProjectId <= 0)
            return;
        await Task.WhenAll(LoadDetails(), OutcropContainer.Refresh(ProjectId));
    }

    async Task LoadDetails()
    {
        _project = await App.serviceManager.ProjectService.Get(ProjectId);
        if (_project is null)
            return;
        var count = await App.serviceManager.OutcropService.Count(ProjectId);
        Header.Title = _project.Title ?? "Outcrops";
        Details.Show(
        [
            ("Date", _project.Date?.ToString("dd MMM, yyyy")),
            ("Outcrops", count.ToString()),
            ("Latitude", CoordinateRange.Display(_project.Latitude)),
            ("Longitude", CoordinateRange.Display(_project.Longitude)),
        ], _project.Notes);
    }

    public void displayPopup(object sender, EventArgs e) => this.ShowPopup(new AddOutcropPopup(ProjectId));

    async void OnEditClicked(object? sender, EventArgs e)
    {
        if (_project is null)
            return;
        await this.ShowPopupAsync(new AddprojectPopup(App.serviceManager, _project));
        await LoadDetails();
    }

    async void OnExportClicked(object? sender, EventArgs e)
    {
        if (_project is null)
            return;
        var project = _project;
        await Exporter.Prompt(this, project.Title, () => Exporter.LoadProject(project));
    }

    async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (_project is null)
            return;
        try
        {
            var count = await App.serviceManager.OutcropService.Count(ProjectId);
            var contents = count switch
            {
                0 => "The project",
                1 => "The project, its 1 outcrop and its sieve data",
                _ => $"The project, its {count} outcrops and their sieve data"
            };
            if (!await DisplayAlert($"Delete \u201C{_project.Title}\u201D?", $"{contents} will be permanently deleted. This cannot be undone.", "Delete", "Cancel"))
                return;
            await App.serviceManager.ProjectService.Delete(ProjectId);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Could not delete the project", ex.Message, "OK");
        }
    }
}
