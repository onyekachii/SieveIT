using SeiveIT.Entities;
using SeiveIT.Models;
using SeiveIT.Repository.Implementation;
using SeiveIT.Repository.Interface;
using SeiveIT.Services.Interface;
using SeiveIT.Utilities;
using SQLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SeiveIT.Services.Implementation
{
    sealed class ProjectService : IProjectService
    {
        readonly IRepositoryManager _repositoryManager;
        public ProjectService(IRepositoryManager repoManger)
        {
            _repositoryManager = repoManger;
        }

        public async Task<Project> AddProject(Project project)
        {
            project.CreatedOn = DateTime.UtcNow;
            await _repositoryManager.Project.CreateAsync(project);
            return project;
        }

        public async Task<List<Project>> GetAllProject(int page, int limit)
        {
            return await _repositoryManager.Project.FindAll(page, limit);
        }

        public Task<PagedResult<Project>> Search(string? text, SortOption sort, int page, int limit)
        {
            if (string.IsNullOrWhiteSpace(text))
                return _repositoryManager.Project.FindPage(null, [], sort.OrderBy, page, limit);
            var pattern = SearchPattern.Contains(text);
            return _repositoryManager.Project.FindPage(SearchPattern.Match("Title", "Notes"), [pattern, pattern], sort.OrderBy, page, limit);
        }

        public Task<Project?> Get(long id) => _repositoryManager.Project.FindById(id);

        public Task Update(Project project)
        {
            project.UpdatedOn = DateTime.UtcNow;
            return _repositoryManager.Project.UpdateAsync(project);
        }

        public Task Delete(long id) => _repositoryManager.Project.RunInTransactionAsync(conn =>
        {
            conn.Table<SeiveData>().Delete(r => r.ProjectId == id);
            conn.Table<Outcrop>().Delete(o => o.ProjectId == id);
            conn.Delete<Project>(id);
        });
    }
}
