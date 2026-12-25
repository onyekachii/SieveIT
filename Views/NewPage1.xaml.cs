using CommunityToolkit.Maui.Views;
using SeiveIT.Entities;
using SeiveIT.Services.Export;
using SeiveIT.Utilities;
using SeiveIT.ViewModels;
using SeiveIT.Views.popups;

namespace SeiveIT.Views;

[QueryProperty(nameof(ProjectId), "pid")]
[QueryProperty(nameof(OutcropId), "oid")]
public partial class NewPage1 : ContentPage
{
    Outcrop? _outcrop;
    RawDataListViewModel? _analysis;

    public long ProjectId { get; set; }
    public long OutcropId { get; set; }
    public NewPage1()
	{
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        BuildTabs();
        _ = LoadDetails();
    }
    void BuildTabs()
    {
        if (_analysis is not null)
            return;
        _analysis = new RawDataListViewModel(ProjectId, OutcropId);
        var rawData = new RawDataListView(_analysis);
        var results = new ResultsView(_analysis);
        TabContent.Add(rawData);
        TabContent.Add(results);
        Tabs.Add("Raw data", rawData);
        Tabs.Add("Results", results);
        _analysis.RunCompleted += (_, _) => Tabs.Select(results);
    }

    async Task LoadDetails()
    {
        _outcrop = await App.serviceManager.OutcropService.Get(OutcropId);
        if (_outcrop is null)
            return;
        Header.Title = _outcrop.Title ?? "Sieve analysis";
        Details.Show(
        [
            ("Formation", _outcrop.Formation),
            ("Basin", _outcrop.Basin),
            ("Altitude", _outcrop.Altitude?.ToString()),
            ("Latitude", Coordinate.Format(_outcrop.Latitude)),
            ("Longitude", Coordinate.Format(_outcrop.Longitude)),
            ("Date", _outcrop.Date?.ToString("dd MMM, yyyy")),
        ]);
    }

    async void OnEditClicked(object? sender, EventArgs e)
    {
        if (_outcrop is null)
            return;
        await this.ShowPopupAsync(new AddOutcropPopup(ProjectId, _outcrop));
        await LoadDetails();
    }

    async void OnExportClicked(object? sender, EventArgs e)
    {
        if (_outcrop is null || _analysis is null)
            return;
        var outcrop = _outcrop;
        var result = _analysis.RunForExport();
        if (result is null)
            return;
        await Exporter.Prompt(this, outcrop.Title, async () =>
            new Report(await App.serviceManager.ProjectService.Get(ProjectId), [new OutcropReport(outcrop, result, null)], false));
    }

    async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (_outcrop is null)
            return;
        try
        {
            if (!await DisplayAlert($"Delete \u201C{_outcrop.Title}\u201D?", "The outcrop and its sieve data will be permanently deleted. This cannot be undone.", "Delete", "Cancel"))
                return;
            await App.serviceManager.OutcropService.Delete(OutcropId);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Could not delete the outcrop", ex.Message, "OK");
        }
    }
}
