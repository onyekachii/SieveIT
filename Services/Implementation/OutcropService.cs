using SeiveIT.Entities;
using SeiveIT.Models;
using SeiveIT.Repository.Interface;
using SeiveIT.Services.Interface;
using SeiveIT.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SeiveIT.Services.Implementation
{
    sealed class OutcropService : IOutcropService
    {
        readonly IRepositoryManager _repositoryManager;

        public OutcropService(IRepositoryManager repoManger)
        {
            _repositoryManager = repoManger;
        }
        public async Task<Outcrop> AddOutcrop(Outcrop o)
        {
            o.CreatedOn = DateTime.UtcNow;
            await _repositoryManager.Outcrop.CreateAsync(o);
            return o;
        }

        public async Task<List<Outcrop>> GetAllOutcrops(long projectId, int page, int limit)
        {
            return await _repositoryManager.Outcrop.FindByCondition(o => o.ProjectId == projectId).Skip(page * limit).Take(limit).ToListAsync();
        }

        public Task<PagedResult<Outcrop>> Search(long projectId, string? text, SortOption sort, int page, int limit)
        {
            if (string.IsNullOrWhiteSpace(text))
                return _repositoryManager.Outcrop.FindPage("ProjectId = ?", [projectId], sort.OrderBy, page, limit);
            var pattern = SearchPattern.Contains(text);
            return _repositoryManager.Outcrop.FindPage(
                "ProjectId = ? AND " + SearchPattern.Match("Title", "Formation", "Basin"),
                [projectId, pattern, pattern, pattern], sort.OrderBy, page, limit);
        }

        public Task<List<Outcrop>> GetByProject(long projectId) =>
            _repositoryManager.Outcrop.FindByCondition(o => o.ProjectId == projectId).OrderBy(o => o.Title).ToListAsync();

        public Task<int> Count(long projectId) =>
            _repositoryManager.Outcrop.FindByCondition(o => o.ProjectId == projectId).CountAsync();

        public Task<Outcrop?> Get(long id) => _repositoryManager.Outcrop.FindById(id);

        public Task Update(Outcrop outcrop)
        {
            outcrop.UpdatedOn = DateTime.UtcNow;
            return _repositoryManager.Outcrop.UpdateAsync(outcrop);
        }

        public Task Delete(long id) => _repositoryManager.Outcrop.RunInTransactionAsync(conn =>
        {
            conn.Table<SeiveData>().Delete(r => r.OutcropId == id);
            conn.Delete<Outcrop>(id);
        });
    }
}
