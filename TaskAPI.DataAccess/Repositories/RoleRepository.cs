using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TaskAPI.Core.Exceptions;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;
using Task = System.Threading.Tasks.Task;

namespace TaskAPI.DataAccess.Repositories
{
    public class RoleRepository(AppDbContext context) : IRoleRepository
    {
        public async Task<Role> Add(Role role)
        {
            context.Roles.Add(role);
            await SaveChanges();
            return role;
        }

        public async Task<Role> Update(Role role)
        {
            await SaveChanges();
            return role;
        }

        public async Task<Role?> Get(int id)
        {
            return await context.Roles
                .Include(role => role.Permissions)
                .FirstOrDefaultAsync(role => role.Id == id);
        }

        public async Task<List<Role>> GetAll()
        {
            return await context.Roles
                .AsNoTracking()
                .Include(role => role.Permissions)
                .OrderBy(role => role.Id)
                .ToListAsync();
        }

        public async Task<List<Role>> GetByIds(IReadOnlyCollection<int> ids)
        {
            return await context.Roles
                .Where(role => ids.Contains(role.Id))
                .ToListAsync();
        }

        public async Task<int> CountUsers(int roleId)
        {
            return await context.Users
                .CountAsync(user => user.Roles.Any(role => role.Id == roleId));
        }

        public async Task<Dictionary<int, int>> GetUserCounts()
        {
            return await context.Users
                .SelectMany(user => user.Roles)
                .GroupBy(role => role.Id)
                .Select(group => new { RoleId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.RoleId, item => item.Count);
        }

        public async Task<bool> Delete(int roleId)
        {
            var affectedRows = await context.Roles
                .Where(role => role.Id == roleId &&
                               !role.IsSystem &&
                               !context.Users.Any(user => user.Roles.Any(userRole => userRole.Id == roleId)))
                .ExecuteDeleteAsync();

            return affectedRows == 1;
        }

        private async Task SaveChanges()
        {
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is SqlException sqlException &&
                      (sqlException.Number == 2601 || sqlException.Number == 2627) &&
                      sqlException.Message.Contains("IX_Roles_Name", StringComparison.Ordinal))
            {
                throw new TaskApiException(ErrorCodes.Conflict, "Role name already exists.", 409, exception);
            }
        }
    }
}