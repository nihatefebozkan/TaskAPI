using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TaskAPI.Core.Exceptions;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;
using Task = System.Threading.Tasks.Task;

namespace TaskAPI.DataAccess.Repositories
{
    public class UserRepository(AppDbContext context) : IUserRepository
    {
        public async Task AddAsync(User user, int roleID)
        {
            // Varsayılan rol artık silinebilir; silinmişse kullanıcı rolsüz kaydedilir.
            var role = await context.Roles.FirstOrDefaultAsync(r => r.Id == roleID);
            if (role != null)
                user.Roles.Add(role);
            context.Users.Add(user);

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is SqlException sqlException &&
                      (sqlException.Number == 2601 || sqlException.Number == 2627) &&
                      sqlException.Message.Contains("IX_Users_Username", StringComparison.Ordinal))
            {
                throw new TaskApiException(ErrorCodes.Conflict, "Username already exists.", 409, exception);
            }
        }

        public async Task<Domain.Entities.User?> GetByUsername(string username)
        {
            return await context.Users.FirstOrDefaultAsync(user => user.Username == username);
        }

        public async Task<User?> GetById(int id)
        {
            return await context.Users.FirstOrDefaultAsync(user => user.Id == id);
        }

        public async Task<List<RolePermission>> GetRolePermissions(int userId)
        {
            return await context.Users
                .Where(user => user.Id == userId)
                .SelectMany(user => user.Roles)
                .SelectMany(role => role.Permissions)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<User?> GetWithRoles(int id)
        {
            return await context.Users
                .Include(user => user.Roles)
                .FirstOrDefaultAsync(user => user.Id == id);
        }

        public async Task<List<User>> GetAll(UserFilterDto filter)
        {
            var query = context.Users
                .AsNoTracking()
                .Include(user => user.Roles)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Username))
            {
                var username = filter.Username.Trim();
                query = query.Where(user => EF.Functions.Collate(user.Username, "SQL_Latin1_General_CP1_CI_AS").Contains(username));
            }

            if (filter.RoleId.HasValue)
                query = query.Where(user => user.Roles.Any(role => role.Id == filter.RoleId.Value));

            if (filter.CreatedFrom.HasValue)
                query = query.Where(user => user.CreatedAt >= filter.CreatedFrom.Value);

            if (filter.CreatedTo.HasValue)
                query = query.Where(user => user.CreatedAt <= filter.CreatedTo.Value);

            return await query
                .OrderBy(user => user.Id)
                .ToListAsync();
        }

        public async Task<Dictionary<int, string>> GetUsernames(IReadOnlyCollection<int> ids)
        {
            return await context.Users
                .Where(user => ids.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, user => user.Username);
        }

        public async Task SaveChanges()
        {
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is SqlException sqlException &&
                      (sqlException.Number == 547 || sqlException.Number == 2601 || sqlException.Number == 2627) &&
                      sqlException.Message.Contains("UserRole", StringComparison.Ordinal))
            {
                throw new TaskApiException(ErrorCodes.Conflict, "User roles changed. Please try again.", 409, exception);
            }
        }
        public async Task<bool> ChangePassword(int userId, string currentPasswordHash, string newPasswordHash)
        {
            var affectedRows = await context.Users
                .Where(user => user.Id == userId && user.PasswordHash == currentPasswordHash)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(user => user.PasswordHash, newPasswordHash));

            return affectedRows == 1;
        }

        public async Task<UserSession?> GetSession(string tokenHash)
        {
            return await context.UserSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(session => session.TokenHash == tokenHash);
        }

        // Yeni oturum eklenir; süresi dolanlar silinir, en fazla maxSessions oturum tutulur (en eskiler gider).
        public async System.Threading.Tasks.Task AddSession(UserSession session, int maxSessions)
        {
            await context.UserSessions
                .Where(item => item.UserId == session.UserId && item.ExpireAt <= session.CreatedAt)
                .ExecuteDeleteAsync();

            var keepIds = await context.UserSessions
                .Where(item => item.UserId == session.UserId)
                .OrderByDescending(item => item.LastUsedAt)
                .Take(Math.Max(0, maxSessions - 1))
                .Select(item => item.Id)
                .ToListAsync();

            await context.UserSessions
                .Where(item => item.UserId == session.UserId && !keepIds.Contains(item.Id))
                .ExecuteDeleteAsync();

            context.UserSessions.Add(session);
            await context.SaveChangesAsync();
        }

        public async Task<bool> RotateSession(string oldTokenHash, string newTokenHash, DateTime now)
        {
            var affectedRows = await context.UserSessions
                .Where(session => session.TokenHash == oldTokenHash && session.ExpireAt > now)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(session => session.TokenHash, newTokenHash)
                    .SetProperty(session => session.LastUsedAt, now));

            return affectedRows == 1;
        }

        public async System.Threading.Tasks.Task DeleteSession(string tokenHash)
        {
            await context.UserSessions
                .Where(session => session.TokenHash == tokenHash)
                .ExecuteDeleteAsync();
        }

        // Şifre değişince bu cihaz dışındaki oturumlar kapanır.
        public async System.Threading.Tasks.Task DeleteOtherSessions(int userId, string? keepTokenHash)
        {
            await context.UserSessions
                .Where(session => session.UserId == userId && session.TokenHash != keepTokenHash)
                .ExecuteDeleteAsync();
        }

        public async Task<bool> SetAvatar(int userId, string? avatarFile)
        {
            var affectedRows = await context.Users
                .Where(user => user.Id == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.AvatarFile, avatarFile));

            return affectedRows == 1;
        }

        public async Task<bool> SetCulture(int userId, string culture)
        {
            var affectedRows = await context.Users
                .Where(user => user.Id == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.Culture, culture));

            return affectedRows == 1;
        }

        public async Task<bool> SetGitHubLogin(int userId, string? login)
        {
            var affectedRows = await context.Users
                .Where(user => user.Id == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.GitHubLogin, login));

            return affectedRows == 1;
        }

        // GitHub kullanıcı adları büyük-küçük harf duyarsızdır.
        public async Task<bool> IsGitHubLoginTaken(string login, int exceptUserId)
        {
            var lowered = login.ToLower();
            return await context.Users.AnyAsync(user => user.Id != exceptUserId && user.GitHubLogin != null && user.GitHubLogin.ToLower() == lowered);
        }

        public async Task<Dictionary<string, int>> GetGitHubLogins()
        {
            var pairs = await context.Users
                .AsNoTracking()
                .Where(user => user.GitHubLogin != null)
                .Select(user => new { user.Id, user.GitHubLogin })
                .ToListAsync();

            return pairs
                .GroupBy(pair => pair.GitHubLogin!.ToLowerInvariant())
                .ToDictionary(group => group.Key, group => group.First().Id);
        }

        public async Task<bool> SetTheme(int userId, string theme)
        {
            var affectedRows = await context.Users
                .Where(user => user.Id == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.Theme, theme));

            return affectedRows == 1;
        }

        // Projeye eklenebilecek kullanıcılar: yönetici ve mevcut üyeler hariç, adı aramayı içerenler.
        public async Task<List<User>> SearchForProject(int projectId, int managerId, string search, int take)
        {
            return await context.Users
                .AsNoTracking()
                .Where(user => user.Id != managerId &&
                               user.Username.Contains(search) &&
                               !context.ProjectMembers.Any(member => member.ProjectId == projectId && member.UserId == user.Id))
                .OrderBy(user => user.Username)
                .Take(take)
                .ToListAsync();
        }
    }
}