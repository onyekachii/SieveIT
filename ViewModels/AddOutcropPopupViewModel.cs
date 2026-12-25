using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SeiveIT.Entities;
using SeiveIT.Services;
using SeiveIT.Services.Interface;
using SeiveIT.Utilities;
using System.Globalization;

namespace SeiveIT.ViewModels
{
    public partial class AddOutcropPopupViewModel : ObservableObject
    {
        readonly IServiceManager _sm;
        Func<Task> _closeAction;
        readonly long _projectId;
        readonly Outcrop? _existing;
        readonly CancellationTokenSource _closed = new();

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
            Altitude = existing.Altitude?.ToString(CultureInfo.InvariantCulture);
            Formation = existing.Formation ?? string.Empty;
            Latitude = Coordinate.Format(existing.Latitude);
            Longitude = Coordinate.Format(existing.Longitude);
        }

        [ObservableProperty]
        private string _title;
        [ObservableProperty]
        private DateTime? _date = DateTime.Today;
        [ObservableProperty]
        private string _basin;
        [ObservableProperty]
        private string? _altitude;
        [ObservableProperty]
        private string _formation;
        [ObservableProperty]
        private string? _latitude;
        [ObservableProperty]
        private string? _longitude;
        [ObservableProperty]
        private string? _locationStatus;

        public void StopLocating() => _closed.Cancel();

        [RelayCommand]
        private async Task UseMyLocation()
        {
            try
            {
                if (!await LocationCapture.RequestPermission())
                {
                    LocationStatus = "Location access is off for SieveIT.";
                    if (await Shell.Current.DisplayAlert("Location access is off", "Allow SieveIT to use your location in Settings, then try again.", "Open Settings", "Cancel"))
                        AppInfo.ShowSettingsUI();
                    return;
                }
                LocationStatus = "Finding your location\u2026";
                var location = await LocationCapture.Capture(
                    l => LocationStatus = $"Accurate to {Metres(l.Accuracy)}, improving\u2026", _closed.Token);
                if (location is null)
                {
                    LocationStatus = "No position found. Move into the open and try again.";
                    return;
                }
                Latitude = Coordinate.Format(location.Latitude);
                Longitude = Coordinate.Format(location.Longitude);
                var altitude = LocationCapture.AltitudeOf(location);
                if (altitude is not null)
                    Altitude = Math.Round(altitude.Value).ToString("0", CultureInfo.InvariantCulture);
                LocationStatus = Describe(location, altitude is not null);
            }
            catch (OperationCanceledException)
            {
            }
            catch (FeatureNotEnabledException)
            {
                LocationStatus = "Location is turned off on this device. Turn it on and try again.";
            }
            catch (FeatureNotSupportedException)
            {
                LocationStatus = "This device cannot find its location.";
            }
            catch (Exception)
            {
                LocationStatus = "Could not get your location. Try again.";
            }
        }

        static string Describe(Location location, bool hasAltitude)
        {
            var text = $"Position accurate to {Metres(location.Accuracy)}.";
            if (location.ReducedAccuracy || location.Accuracy > 100)
                text += " This is rough: allow precise location, or move into the open and try again.";
            if (!hasAltitude)
                return text + " Altitude was not available.";
            if (location.VerticalAccuracy > 0)
                text += $" Altitude accurate to {Metres(location.VerticalAccuracy)}.";
            if (location.AltitudeReferenceSystem == AltitudeReferenceSystem.Ellipsoid)
                text += " GPS altitude can differ from height above sea level by tens of metres.";
            return text;
        }

        static string Metres(double? value) => value is null ? "an unknown distance" : $"about {Math.Max(1, Math.Round(value.Value)):0} m";

        [RelayCommand]
        private async Task Save()
        {
            if (string.IsNullOrWhiteSpace(Title))
            {
                await Shell.Current.DisplayAlert("Title needed", "Enter a title for the outcrop.", "OK");
                return;
            }
            if (!Coordinate.TryParse(Altitude, 10000, out var altitude))
            {
                await Shell.Current.DisplayAlert("Check the altitude", "Enter the altitude as a number of metres, or leave it blank.", "OK");
                return;
            }
            int? metres = altitude is null ? null : (int)Math.Round(altitude.Value);
            if (!Coordinate.TryParse(Latitude, 90, out var latitude) || !Coordinate.TryParse(Longitude, 180, out var longitude))
            {
                await Shell.Current.DisplayAlert("Check the coordinates", "Use decimal degrees, such as 6.4541 or -3.25. Latitude runs from -90 to 90 and longitude from -180 to 180.", "OK");
                return;
            }
            if (latitude is null != longitude is null)
            {
                await Shell.Current.DisplayAlert("Check the coordinates", "Enter both latitude and longitude, or leave both blank.", "OK");
                return;
            }
            try
            {
                if (_existing is not null)
                {
                    await Update(_existing.Id, metres, latitude, longitude);
                    await Cancel();
                    return;
                }
                var outcrop = await _sm.OutcropService.AddOutcrop(new Outcrop
                {
                    Date = Date,
                    Basin = Basin,
                    Altitude = metres,
                    Latitude = latitude,
                    Longitude = longitude,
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

        async Task Update(long id, int? metres, double? latitude, double? longitude)
        {
            var outcrop = await _sm.OutcropService.Get(id)
                ?? throw new InvalidOperationException("The outcrop no longer exists.");
            outcrop.Title = Title;
            outcrop.Date = Date;
            outcrop.Basin = Basin;
            outcrop.Altitude = metres;
            outcrop.Latitude = latitude;
            outcrop.Longitude = longitude;
            outcrop.Formation = Formation;
            await _sm.OutcropService.Update(outcrop);
        }

        [RelayCommand()]
        private async Task Cancel() =>
           await _closeAction();
    }
}
