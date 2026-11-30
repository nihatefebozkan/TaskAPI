using TaskAPI.Domain.Entities;

namespace TaskAPI.Domain.Interfaces
{
    public interface IRoleRepository
    {
        Task<Role> Add(Role role);
        Task<Role> Update(Role role);
        Task<Role?> Get(int id);
        Task<List<Role>> GetAll();
        Task<int> CountUsers(int roleId);
        Task<Dictionary<int, int>> GetUserCounts();
        Task<bool> Delete(int roleId);
        Task<List<Role>> GetByIds(IReadOnlyCollection<int> ids);
    }
}