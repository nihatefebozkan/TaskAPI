using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TaskAPI.Core.Rules.Business;
using TaskAPI.DataAccess.Context;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.DataAccess.Initialization
{
    public class AdminSeeder(
        AppDbContext context,
        IPasswordHasher passwordHasher,
        IConfiguration configuration,
        ILogger<AdminSeeder> logger)
    {
        public void Seed()
        {
            var username = configuration["Admin:Username"];
            var password = configuration["Admin:Password"];

            RoleRules.EnsureAdminSeedConfiguration(username, password);

            var existingUser = context.Users
                .Include(user => user.Roles)
                .FirstOrDefault(user => user.Username == username);

            if (existingUser is not null)
            {
                RoleRules.EnsureExistingAdmin(existingUser.Roles.Any(role => role.Id == RoleRules.AdminRoleId), username!);
                return;
            }

            var adminRole = context.Roles.Single(role => role.Id == RoleRules.AdminRoleId);
            var admin = new User(username!, passwordHasher.Hash(password!), DateTime.UtcNow);
            admin.Roles.Add(adminRole);

            context.Users.Add(admin);
            context.SaveChanges();

            logger.LogInformation("Main admin account {Username} was created.", username);
        }
    }
}