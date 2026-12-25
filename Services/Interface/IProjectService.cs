using SeiveIT.Entities;
using SeiveIT.Models;
using SQLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SeiveIT.Services.Interface
{
    public interface IProjectService
    {
        Task<Project> AddProject(Project project);
        Task<List<Project>> GetAllProject(int page, int limit);
        Task<PagedResult<Project>> Search(string? text, SortOption sort, int page, int limit);
        Task<Project?> Get(long id);
        Task Update(Project project);
        Task Delete(long id);
    }
}
