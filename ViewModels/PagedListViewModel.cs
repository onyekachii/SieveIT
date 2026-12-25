using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SeiveIT.Models;

namespace SeiveIT.ViewModels
{
    public abstract partial class PagedListViewModel<T> : ObservableObject
    {
        const int PageSize = 25;
        const int SearchDelayMs = 250;

        int _page;
        int _shownPage;
        int _request;

        public event EventHandler? PageChanged;

        protected PagedListViewModel(IReadOnlyList<SortOption> sortOptions)
        {
            SortOptions = sortOptions;
        }

        public IReadOnlyList<SortOption> SortOptions { get; }

        [ObservableProperty]
        IReadOnlyList<T> _items = [];
        [ObservableProperty]
        string? _searchText;
        [ObservableProperty]
        int _sortIndex;
        [ObservableProperty]
        bool _hasItems;
        [ObservableProperty]
        bool _isEmpty;
        [ObservableProperty]
        bool _hasNoMatches;
        [ObservableProperty]
        bool _hasPages;
        [ObservableProperty]
        string _pageText = string.Empty;
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(PreviousCommand))]
        bool _canGoBack;
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(NextCommand))]
        bool _canGoForward;

        protected abstract Task<PagedResult<T>> Fetch(string? search, SortOption sort, int page, int limit);

        partial void OnSearchTextChanged(string? value)
        {
            _page = 0;
            _ = LoadAsync(SearchDelayMs);
        }

        partial void OnSortIndexChanged(int value)
        {
            if (value < 0)
                return;
            _page = 0;
            _ = LoadAsync();
        }

        [RelayCommand(CanExecute = nameof(CanGoBack))]
        Task Previous()
        {
            _page--;
            return LoadAsync();
        }

        [RelayCommand(CanExecute = nameof(CanGoForward))]
        Task Next()
        {
            _page++;
            return LoadAsync();
        }

        public async Task LoadAsync(int delayMs = 0)
        {
            int request = ++_request;
            if (delayMs > 0)
            {
                await Task.Delay(delayMs);
                if (request != _request)
                    return;
            }

            try
            {
                var sort = SortOptions[Math.Max(0, SortIndex)];
                var result = await Fetch(SearchText, sort, _page, PageSize);
                if (request != _request)
                    return;
                int lastPage = Math.Max(0, (result.Total - 1) / PageSize);
                if (_page > lastPage)
                {
                    _page = lastPage;
                    await LoadAsync();
                    return;
                }

                Items = result.Items;
                HasItems = result.Total > 0;
                HasNoMatches = result.Total == 0 && !string.IsNullOrWhiteSpace(SearchText);
                IsEmpty = result.Total == 0 && !HasNoMatches;
                HasPages = lastPage > 0;
                CanGoBack = _page > 0;
                CanGoForward = _page < lastPage;
                int first = _page * PageSize + 1;
                if (_page != _shownPage)
                {
                    _shownPage = _page;
                    PageChanged?.Invoke(this, EventArgs.Empty);
                }
                PageText = HasItems ? $"{first}\u2013{first + result.Items.Count - 1} of {result.Total}" : string.Empty;
            }
            catch (Exception e)
            {
                await Shell.Current.DisplayAlert("Could not load the list", e.Message, "OK");
            }
        }
    }
}
