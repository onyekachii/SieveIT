using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OxyPlot;
using SeiveIT.Entities;
using SeiveIT.Models;
using SeiveIT.Services.Interface;
using System.Collections.ObjectModel;
using System.ComponentModel;
using SeiveIT.Utilities;

namespace SeiveIT.ViewModels
{
    public partial class RawDataListViewModel : ObservableObject
    {
        IServiceManager _serviceManager = App.serviceManager;
        public long Pid { get; set; }
        public long Oid { get; set; }
        public ObservableCollection<RawDataViewModel> Rows { get; set; }
        public List<RawDataViewModel> RemovedRows { get; set; } = new List<RawDataViewModel>();
        [ObservableProperty]
        double _totalWeight;
        [ObservableProperty]
        double _totalInd;
        [ObservableProperty]
        PlotModel _plotModeler;
        [ObservableProperty]
        PlotModel _plotModeler2;
        [ObservableProperty]
        string _finalResult;
        [ObservableProperty]
        string _finalResult2;
        [ObservableProperty]
        bool _hasCheckedRows;
        [ObservableProperty]
        bool _isOutdated;

        List<(float Phi, string Weight)> _lastRun = [];

        public event EventHandler? RunCompleted;


        public RawDataListViewModel(long pid, long oid)
        {
            Pid = pid;
            Oid = oid;            
            Load();
            Rows.CollectionChanged += (_, _) => CheckOutdated();
        }

        List<(float Phi, string Weight)> Inputs() => Rows.Select(r => (r.PhiScale, r.Weight)).ToList();

        void CheckOutdated() => IsOutdated = PlotModeler is not null && !Inputs().SequenceEqual(_lastRun);

        private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            HasCheckedRows = Rows.Any(r => r.IsChecked);
            if (e.PropertyName is nameof(RawDataViewModel.Weight) or nameof(RawDataViewModel.PhiScale))
                CheckOutdated();
        }

        void Load()
        {
            List<SeiveData> data = Task.Run(async ()=> await _serviceManager.RawDataService.Get(Pid, Oid)).Result;
            if (data.Count > 0)
            {
                Rows = new ObservableCollection<RawDataViewModel>(data.OrderBy(d => d.PhiScale).Select(r => new RawDataViewModel
                {
                    PhiScale = r.PhiScale,
                    MiliScale = Math.Round( Math.Pow(2, -r.PhiScale), 3, MidpointRounding.AwayFromZero ),
                    Weight = r.Weight.ToString(),
                    Id = r.Id
                }));
                foreach (var item in Rows)
                {
                    item.PropertyChanged += OnPropertyChanged;
                }
                Calculate();
            }
            else
            {
                Rows = new ObservableCollection<RawDataViewModel>(RawData.GetRows()
                .Select(r => new RawDataViewModel
                {
                    MiliScale = Math.Round(Math.Pow(2, -r.PhiScale), 3, MidpointRounding.AwayFromZero),
                    CummWeight = r.CummWeight,
                    IndWeight = r.IndWeight,
                    PhiScale = r.PhiScale,
                    RowNumber = r.RolNum,
                    Weight = r.Weight.ToString(),
                    CummPassing = r.CummPassing                    
                }));
                foreach (var item in Rows)
                {
                    item.PropertyChanged += OnPropertyChanged;
                }
            }
        }

        public SieveResult? Result { get; private set; }

        public SieveResult? RunForExport()
        {
            Calculate();
            return Result;
        }

        [RelayCommand]
        void Run()
        {
            Calculate();
            if (Result is not null)
                RunCompleted?.Invoke(this, EventArgs.Empty);
        }

        void Calculate()
        {
            Result = null;
            try
            {
                if(Rows.Any(r => string.IsNullOrWhiteSpace(r.Weight)))
                {
                    Shell.Current.DisplayAlert("Invalid data", $"Weights cannot be empty: Check weights input", "OK");
                    return;
                }
                var weights = new Dictionary<RawDataViewModel, double>();
                foreach (var row in Rows)
                {
                    if (!double.TryParse(row.Weight, out var w) || double.IsNaN(w) || double.IsInfinity(w) || w < 0)
                    {
                        Shell.Current.DisplayAlert("Invalid data", $"'{row.Weight}' is not a valid weight. Weights must be numbers that are zero or greater.", "OK");
                        return;
                    }
                    weights[row] = w;
                }

                if (!SieveAnalysis.TryRun(Rows.Select(r => (r.PhiScale, weights[r])), out var result, out var error))
                {
                    Shell.Current.DisplayAlert("Invalid data", error, "OK");
                    return;
                }

                TotalWeight = Math.Round(result.Total, 1);
                foreach (var (row, values) in Rows.OrderBy(r => r.PhiScale).Zip(result.Rows))
                {
                    row.MiliScale = values.Mm;
                    row.IndWeight = values.Individual;
                    row.CummWeight = values.Cumulative;
                    row.CummPassing = values.Passing;
                }
                TotalInd = Math.Round(result.Cumulative[^1]);
                PlotModeler = SieveCharts.Create(result.Phi, result.Cumulative, true);
                FinalResult = result.Grading;
                PlotModeler2 = SieveCharts.Create(result.Phi, result.Cumulative, false);
                FinalResult2 = result.FolkWard;
                Result = result;
                _lastRun = Inputs();
                IsOutdated = false;
            }
            catch (Exception ex)
            {
                Shell.Current.DisplayAlert("An error occured", ex.Message, "OK");
                return;
            }
        }

        [RelayCommand]
        async Task Save()
        {
            try
            {
                var rows = Rows.ToList();
                var data = rows.Select(r => new SeiveData
                {
                    Id = r.Id,
                    PhiScale = r.PhiScale,
                    Weight = float.Parse(r.Weight),
                    OutcropId = Oid,
                    ProjectId = Pid,
                }).ToList();
                await _serviceManager.RawDataService.UpsertSeiveData(data);
                for (int i = 0; i < rows.Count; i++)
                    rows[i].Id = data[i].Id;

                var removeData = RemovedRows.Where(r => r.Id > 0).Select(r => new SeiveData { Id = r.Id }).ToList();
                if (removeData.Count >= 1)
                    await _serviceManager.RawDataService.DeleteAll(removeData);
                RemovedRows.Clear();
                await Toast.Make("Project saved").Show();
                //await Shell.Current.GoToAsync($"project?id={proj.Id}");
            }
            catch (SQLite.SQLiteException e)
            {
                var a = e.GetType();
                string errMsg = e.Message.Contains("UNIQUE constraint failed") ? "Title already exists" : "Unable to Save data, send us a mail";
                await Toast.Make(errMsg).Show();
            }
            catch (Exception e)
            {
                await Toast.Make("An error has occured, send us a mail").Show();
            }
        }

        [RelayCommand]
        void RemoveRows()
        {
            for (int i = Rows.Count - 1; i >= 0; i--)
            {
                if (Rows[i].IsChecked)
                {
                    RemovedRows.Add(Rows[i]);
                    Rows.RemoveAt(i);
                }
            }
        }

        [RelayCommand]
        void AddRow(bool Up)
        {
            var row = new RawDataViewModel();
            row.PropertyChanged += OnPropertyChanged;
            if(Up)
                Rows.Insert(0, row);
            else
                Rows.Add(row);

        }
    }
}