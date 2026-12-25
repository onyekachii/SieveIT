using SeiveIT.Models;

namespace SeiveIT.ViewModels
{
    public class OutcropListViewModel : PagedListViewModel<OutcropViewModel>
    {
        readonly long _projectId;

        public OutcropListViewModel(long projectId) : base(Models.SortOptions.Outcrops)
        {
            _projectId = projectId;
        }

        protected override async Task<PagedResult<OutcropViewModel>> Fetch(string? search, SortOption sort, int page, int limit)
        {
            var result = await App.serviceManager.OutcropService.Search(_projectId, search, sort, page, limit);
            return new PagedResult<OutcropViewModel>(result.Items.Select(o => new OutcropViewModel(o)).ToList(), result.Total);
        }
    }
}
