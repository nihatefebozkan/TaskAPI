using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;

namespace TaskAPI.Domain.Interfaces
{
    public interface IUserRepository
    {
        Task<User?> GetByUsername(string username);
        System.Threading.Tasks.Task AddAsync(User user, int roleID);
        Task<User?> GetById(int id);
        Task<List<RolePermission>> GetRolePermissions(int userId);
        Task<User?> GetWithRoles(int id);
        Task<List<User>> GetAll(UserFilterDto filter);
        Task<Dictionary<int, string>> GetUsernames(IReadOnlyCollection<int> ids);
        System.Threading.Tasks.Task SaveChanges();
        Task<bool> ChangePassword(int userId, string currentPasswordHash, string newPasswordHash);
        Task<UserSession?> GetSession(string tokenHash);
        System.Threading.Tasks.Task AddSession(UserSession session, int maxSessions);
        Task<bool> RotateSession(string oldTokenHash, string newTokenHash, DateTime now);
        System.Threading.Tasks.Task DeleteSession(string tokenHash);
        System.Threading.Tasks.Task DeleteOtherSessions(int userId, string? keepTokenHash);
        Task<bool> SetCulture(int userId, string culture);
        Task<bool> SetTheme(int userId, string theme);
        Task<bool> SetGitHubLogin(int userId, string? login);
        Task<bool> IsGitHubLoginTaken(string login, int exceptUserId);
        // GitHub kullanıcı adı (küçük harf) → kullanıcı Id.
        Task<Dictionary<string, int>> GetGitHubLogins();
        Task<bool> SetAvatar(int userId, string? avatarFile);
        Task<List<User>> SearchForProject(int projectId, int managerId, string search, int take);
    }
}
