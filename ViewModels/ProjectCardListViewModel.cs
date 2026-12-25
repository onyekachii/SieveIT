using SeiveIT.Models;

namespace SeiveIT.ViewModels
{
    public class ProjectCardListViewModel : PagedListViewModel<ProjectCardViewModel>
    {
        public ProjectCardListViewModel() : base(Models.SortOptions.Projects)
        {
        }

        protected override async Task<PagedResult<ProjectCardViewModel>> Fetch(string? search, SortOption sort, int page, int limit)
        {
            var result = await App.serviceManager.ProjectService.Search(search, sort, page, limit);
            var cards = result.Items.Select(p => new ProjectCardViewModel(new ProjectCardModel
            {
                Id = p.Id,
                Date = p.Date,
                Title = p.Title,
            })).ToList();
            return new PagedResult<ProjectCardViewModel>(cards, result.Total);
        }
    }
}
