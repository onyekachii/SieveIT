using SeiveIT.Entities;
using SeiveIT.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SeiveIT.Services.Interface
{
    public interface IOutcropService
    {
        Task<Outcrop> AddOutcrop(Outcrop o);
        Task<List<Outcrop>> GetAllOutcrops(long projectid, int page, int limit);
        Task<PagedResult<Outcrop>> Search(long projectId, string? text, SortOption sort, int page, int limit);
        Task<List<Outcrop>> GetByProject(long projectId);
        Task<int> Count(long projectId);
        Task<Outcrop?> Get(long id);
        Task Update(Outcrop outcrop);
        Task Delete(long id);
    }
}
