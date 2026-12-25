using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Maui.Views;
using System.Windows.Input;
using CommunityToolkit.Maui.Alerts;
using SeiveIT.Services.Interface;
using SeiveIT.Entities;
using SeiveIT.Utilities;

namespace SeiveIT.ViewModels
{
    public partial class AddprojectPopupViewModel : ObservableObject
    {
        Func<Task> closeCallback;
        readonly IServiceManager _serviceManager;
        readonly Project? _existing;

        public string Heading => _existing is null ? "New project" : "Edit project";

        public AddprojectPopupViewModel(Func<Task> closeAction, IServiceManager sm, Project? existing = null)
        {
            closeCallback = closeAction;
            _serviceManager = sm;
            _existing = existing;
            if (existing is null)
                return;
            Title = existing.Title;
            Date = existing.Date;
            Notes = existing.Notes;
            (LatitudeL, LatitudeH) = CoordinateRange.Parse(existing.Latitude);
            (LongitudeL, LongitudeH) = CoordinateRange.Parse(existing.Longitude);
        }

        [ObservableProperty]
        private string? _title;
        [ObservableProperty]
        private DateTime? _date = DateTime.Today;
        [ObservableProperty]
        private string? _latitudeH;
        [ObservableProperty]
        private string? _latitudeL;
        [ObservableProperty]
        private string? _longitudeH;
        [ObservableProperty]
        private string? _longitudeL;

        [ObservableProperty]
        private string? _notes;

        [RelayCommand]
        private async Task Save()
        {
            if (string.IsNullOrWhiteSpace(Title))
            {
                await Shell.Current.DisplayAlert("Title needed", "Enter a title for the project.", "OK");
                return;
            }
            try
            {
                if (_existing is not null)
                {
                    await Update(_existing);
                    await Cancel();
                    return;
                }
                var proj = await _serviceManager.ProjectService.AddProject(new Project
                {
                    Date = Date,
                    Latitude = CoordinateRange.Format(LatitudeL, LatitudeH),
                    Longitude = CoordinateRange.Format(LongitudeL, LongitudeH),
                    Notes = Notes,
                    Title = Title
                });

                await Cancel();
                await Shell.Current.GoToAsync($"project?id={proj.Id}");
            }
            catch (SQLite.SQLiteException e)
            {
                var a = e.GetType();
                string errMsg = e.Message.Contains("UNIQUE constraint failed") ? "Title already exists" : "Unable to Save data, send us a mail";
                await Application.Current.MainPage.DisplayAlert("Error", errMsg, "OK");
            }
            catch(Exception e)
            {
                await Toast.Make("An error has occured, send us a mail").Show();
            }
        }

        async Task Update(Project existing)
        {
            var project = await _serviceManager.ProjectService.Get(existing.Id)
                ?? throw new InvalidOperationException("The project no longer exists.");
            project.Title = Title;
            project.Date = Date;
            project.Notes = Notes;
            if (CoordinateRange.Parse(existing.Latitude) != (LatitudeL, LatitudeH))
                project.Latitude = CoordinateRange.Format(LatitudeL, LatitudeH);
            if (CoordinateRange.Parse(existing.Longitude) != (LongitudeL, LongitudeH))
                project.Longitude = CoordinateRange.Format(LongitudeL, LongitudeH);
            await _serviceManager.ProjectService.Update(project);
        }

        [RelayCommand()]
        private async Task Cancel() =>       
            await closeCallback();
        
    }
}
