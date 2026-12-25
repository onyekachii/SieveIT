using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SeiveIT.Entities;
using SeiveIT.Services.Interface;

namespace SeiveIT.ViewModels
{
    public partial class AddOutcropPopupViewModel : ObservableObject
    {
        readonly IServiceManager _sm;
        Func<Task> _closeAction;
        readonly long _projectId;
        readonly Outcrop? _existing;

        public string Heading => _existing is null ? "New outcrop" : "Edit outcrop";

        public AddOutcropPopupViewModel(long projectid, Func<Task> closeAction, Outcrop? existing = null)
        {
            _sm = App.serviceManager;
            _projectId = projectid;
            _closeAction = closeAction;
            _existing = existing;
            if (existing is null)
                return;
            Title = existing.Title ?? string.Empty;
            Date = existing.Date;
            Basin = existing.Basin ?? string.Empty;
            Altitude = existing.Altitude ?? 0;
            Formation = existing.Formation ?? string.Empty;
        }

        [ObservableProperty]
        private string _title;
        [ObservableProperty]
        private DateTime? _date = DateTime.Today;
        [ObservableProperty]
        private string _basin;
        [ObservableProperty]
        private int _altitude;
        [ObservableProperty]
        private string _formation;

        [RelayCommand]
        private async Task Save()
        {
            if (string.IsNullOrWhiteSpace(Title))
            {
                await Shell.Current.DisplayAlert("Title needed", "Enter a title for the outcrop.", "OK");
                return;
            }
            try
            {
                if (_existing is not null)
                {
                    await Update(_existing.Id);
                    await Cancel();
                    return;
                }
                var outcrop = await _sm.OutcropService.AddOutcrop(new Outcrop
                {
                    Date = Date,
                    Basin = Basin,
                    Altitude = Altitude,
                    Formation = Formation,
                    Title = Title,
                    ProjectId = _projectId                
                });
                await Cancel();
                await Shell.Current.GoToAsync($"new?pid={_projectId}&oid={outcrop.Id}");
            }
            catch (SQLite.SQLiteException e)
            {
                var a = e.GetType();
                string errMsg = e.Message.Contains("UNIQUE constraint failed") ? "Title already exists in this or another project" : "Unable to Save data, send us a mail";
                await Toast.Make(errMsg).Show();
            }
            catch (Exception e)
            {
                await Toast.Make("An error has occured, send us a mail").Show();
            }
        }

        async Task Update(long id)
        {
            var outcrop = await _sm.OutcropService.Get(id)
                ?? throw new InvalidOperationException("The outcrop no longer exists.");
            outcrop.Title = Title;
            outcrop.Date = Date;
            outcrop.Basin = Basin;
            outcrop.Altitude = Altitude;
            outcrop.Formation = Formation;
            await _sm.OutcropService.Update(outcrop);
        }

        [RelayCommand()]
        private async Task Cancel() =>
           await _closeAction();
    }
}
