using Microsoft.EntityFrameworkCore;
using TaskAPI.Core.Rules.Business;
using TaskAPI.DataAccess.Configurations;
using TaskAPI.Domain.Enums;


namespace TaskAPI.DataAccess.Context
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<TaskAPI.Domain.Entities.Task> Tasks { get; set; }
        public DbSet<TaskAPI.Domain.Entities.Role> Roles { get; set; }
        public DbSet<TaskAPI.Domain.Entities.RolePermission> RolePermissions { get; set; }
        public DbSet<TaskAPI.Domain.Entities.User> Users { get; set; }
        public DbSet<TaskAPI.Domain.Entities.Project> Projects { get; set; }
        public DbSet<TaskAPI.Domain.Entities.ProjectMember> ProjectMembers { get; set; }
        public DbSet<TaskAPI.Domain.Entities.ProjectMemberPermission> ProjectMemberPermissions { get; set; }
        public DbSet<TaskAPI.Domain.Entities.TaskCandidate> TaskCandidates { get; set; }
        public DbSet<TaskAPI.Domain.Entities.Notification> Notifications { get; set; }
        public DbSet<TaskAPI.Domain.Entities.ProjectColumn> ProjectColumns { get; set; }
        public DbSet<TaskAPI.Domain.Entities.SourceConnection> SourceConnections { get; set; }
        public DbSet<TaskAPI.Domain.Entities.SourceCommit> SourceCommits { get; set; }
        public DbSet<TaskAPI.Domain.Entities.SourceCommitFile> SourceCommitFiles { get; set; }
        public DbSet<TaskAPI.Domain.Entities.SourceSync> SourceSyncs { get; set; }
        public DbSet<TaskAPI.Domain.Entities.SourceCommitTask> SourceCommitTasks { get; set; }
        public DbSet<TaskAPI.Domain.Entities.SourceAuthorLink> SourceAuthorLinks { get; set; }
        public DbSet<TaskAPI.Domain.Entities.SourcePush> SourcePushes { get; set; }
        public DbSet<TaskAPI.Domain.Entities.TaskComment> TaskComments { get; set; }
        public DbSet<TaskAPI.Domain.Entities.ProjectLabel> ProjectLabels { get; set; }
        public DbSet<TaskAPI.Domain.Entities.TaskLabel> TaskLabels { get; set; }
        public DbSet<TaskAPI.Domain.Entities.TaskAttachment> TaskAttachments { get; set; }
        public DbSet<TaskAPI.Domain.Entities.SubTask> SubTasks { get; set; }
        public DbSet<TaskAPI.Domain.Entities.UserSession> UserSessions { get; set; }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
            configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<TaskAPI.Domain.Entities.SourceConnection>(connection =>
            {
                connection.HasKey(item => item.ProjectId);
                connection.Property(item => item.Provider).HasMaxLength(20).IsRequired();
                connection.Property(item => item.Owner).HasMaxLength(100).IsRequired();
                connection.Property(item => item.Repository).HasMaxLength(100).IsRequired();
                connection.Property(item => item.Branch).HasMaxLength(200).IsRequired();
                connection.Property(item => item.EncryptedToken).HasMaxLength(1000).IsRequired();
                connection.Property(item => item.TokenHint).HasMaxLength(10).IsRequired();
                connection.Property(item => item.EncryptedWebhookSecret).HasMaxLength(500).IsRequired();
                connection.Property(item => item.HeadCommit).HasMaxLength(40);
                connection.Property(item => item.HeadMessage).HasMaxLength(200);
                connection.Property(item => item.HeadAuthor).HasMaxLength(100);
                connection.Property(item => item.ETag).HasMaxLength(200);
                connection.Property(item => item.LastError).HasMaxLength(100);
                connection.HasOne<TaskAPI.Domain.Entities.Project>()
                    .WithOne()
                    .HasForeignKey<TaskAPI.Domain.Entities.SourceConnection>(item => item.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<TaskAPI.Domain.Entities.SourceCommit>(commit =>
            {
                commit.Property(item => item.Sha).HasMaxLength(40).IsRequired();
                commit.Property(item => item.Message).HasMaxLength(1000).IsRequired();
                commit.Property(item => item.AuthorName).HasMaxLength(100).IsRequired();
                commit.Property(item => item.AuthorLogin).HasMaxLength(100);
                commit.Property(item => item.AuthorEmail).HasMaxLength(200);
                commit.HasIndex(item => new { item.ProjectId, item.Sha }).IsUnique();
                commit.HasIndex(item => new { item.ProjectId, item.CommittedAt });
                commit.HasMany(item => item.Files)
                    .WithOne()
                    .HasForeignKey(item => item.CommitId)
                    .OnDelete(DeleteBehavior.Cascade);
                commit.HasOne<TaskAPI.Domain.Entities.Project>()
                    .WithMany()
                    .HasForeignKey(item => item.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<TaskAPI.Domain.Entities.SourceCommitFile>(file =>
            {
                file.Property(item => item.Path).HasMaxLength(500).IsRequired();
                file.Property(item => item.Status).HasMaxLength(20).IsRequired();
            });

            modelBuilder.Entity<TaskAPI.Domain.Entities.SourceCommitTask>(reference =>
            {
                reference.HasIndex(item => new { item.ProjectId, item.TaskNumber });
                reference.HasIndex(item => new { item.CommitId, item.TaskNumber }).IsUnique();
                reference.HasOne<TaskAPI.Domain.Entities.SourceCommit>()
                    .WithMany(commit => commit.TaskRefs)
                    .HasForeignKey(item => item.CommitId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Kullanıcıya yabancı anahtar konmaz: kullanıcı silinirse eşleşme yok sayılır.
            modelBuilder.Entity<TaskAPI.Domain.Entities.SourceAuthorLink>(link =>
            {
                link.HasKey(item => new { item.ProjectId, item.AuthorKey });
                link.Property(item => item.AuthorKey).HasMaxLength(220);
                link.HasOne<TaskAPI.Domain.Entities.Project>()
                    .WithMany()
                    .HasForeignKey(item => item.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<TaskAPI.Domain.Entities.SourcePush>(push =>
            {
                push.Property(item => item.PusherLogin).HasMaxLength(100);
                push.Property(item => item.PusherName).HasMaxLength(100).IsRequired();
                push.Property(item => item.PusherEmail).HasMaxLength(200);
                push.Property(item => item.HeadSha).HasMaxLength(40).IsRequired();
                push.HasIndex(item => new { item.ProjectId, item.PushedAt });
                push.HasOne<TaskAPI.Domain.Entities.Project>()
                    .WithMany()
                    .HasForeignKey(item => item.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
                push.HasMany(item => item.Commits)
                    .WithOne()
                    .HasForeignKey(item => item.PushId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<TaskAPI.Domain.Entities.SourcePushCommit>(commit =>
            {
                commit.HasKey(item => new { item.PushId, item.Sha });
                commit.Property(item => item.Sha).HasMaxLength(40);
            });

            modelBuilder.Entity<TaskAPI.Domain.Entities.SourceSync>(sync =>
            {
                sync.HasKey(item => new { item.ProjectId, item.UserId });
                sync.Property(item => item.CommitSha).HasMaxLength(40).IsRequired();
                sync.HasOne<TaskAPI.Domain.Entities.Project>()
                    .WithMany()
                    .HasForeignKey(item => item.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
                sync.HasOne<TaskAPI.Domain.Entities.User>()
                    .WithMany()
                    .HasForeignKey(item => item.UserId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            modelBuilder.Entity<TaskAPI.Domain.Entities.ProjectColumn>(column =>
            {
                column.Property(item => item.Name).HasMaxLength(ColumnRules.MaxNameLength).IsRequired();
                column.HasIndex(item => new { item.ProjectId, item.Order });
                column.HasOne<TaskAPI.Domain.Entities.Project>()
                    .WithMany()
                    .HasForeignKey(item => item.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Görev sütuna bağlı; içinde görev olan sütun silinemez.
            modelBuilder.Entity<TaskAPI.Domain.Entities.Task>()
                .HasOne<TaskAPI.Domain.Entities.ProjectColumn>()
                .WithMany()
                .HasForeignKey(task => task.ColumnId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<TaskAPI.Domain.Entities.Notification>(notification =>
            {
                notification.Property(item => item.ProjectName).HasMaxLength(200).IsRequired();
                notification.Property(item => item.TaskTitle).HasMaxLength(200);
                notification.Property(item => item.ActorUsername).HasMaxLength(256);
                notification.HasIndex(item => new { item.UserId, item.IsRead, item.CreatedAt });
                notification.HasOne<TaskAPI.Domain.Entities.User>()
                    .WithMany()
                    .HasForeignKey(item => item.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<TaskAPI.Domain.Entities.User>()
                .Property(user => user.AvatarFile)
                .HasMaxLength(100);

            modelBuilder.Entity<TaskAPI.Domain.Entities.User>()
                .Property(user => user.Culture)
                .HasMaxLength(5)
                .HasDefaultValue(AccountRules.DefaultCulture);

            modelBuilder.Entity<TaskAPI.Domain.Entities.User>()
                .Property(user => user.Theme)
                .HasMaxLength(10)
                .HasDefaultValue(AccountRules.DefaultTheme);

            modelBuilder.Entity<TaskAPI.Domain.Entities.User>()
                .Property(user => user.GitHubLogin)
                .HasMaxLength(39);

            // Bir GitHub hesabı tek kullanıcıya ait olabilir.
            modelBuilder.Entity<TaskAPI.Domain.Entities.User>()
                .HasIndex(user => user.GitHubLogin)
                .IsUnique()
                .HasFilter("[GitHubLogin] IS NOT NULL");

            // Görev numarası proje içinde benzersizdir. Numarası henüz verilmemiş (0) eski kayıtlar açılışta numaralanır.
            modelBuilder.Entity<TaskAPI.Domain.Entities.Task>()
                .HasIndex(task => new { task.ProjectId, task.Number })
                .IsUnique()
                .HasFilter("[Number] > 0");

            modelBuilder.Entity<TaskAPI.Domain.Entities.Project>()
                .Property(project => project.NextTaskNumber)
                .HasDefaultValue(1);

            modelBuilder.Entity<TaskAPI.Domain.Entities.Task>()
                .HasQueryFilter(task => task.DeletedAt == null);

            modelBuilder.Entity<TaskAPI.Domain.Entities.Task>()
                .HasOne<TaskAPI.Domain.Entities.Project>()
                .WithMany()
                .HasForeignKey(task => task.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TaskAPI.Domain.Entities.Task>()
                .HasOne<TaskAPI.Domain.Entities.User>()
                .WithMany()
                .HasForeignKey(task => task.AssigneeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TaskAPI.Domain.Entities.Task>()
                .HasOne<TaskAPI.Domain.Entities.User>()
                .WithMany()
                .HasForeignKey(task => task.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TaskAPI.Domain.Entities.Task>()
                .HasOne<TaskAPI.Domain.Entities.User>()
                .WithMany()
                .HasForeignKey(task => task.UpdatedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TaskAPI.Domain.Entities.Task>()
                .HasOne<TaskAPI.Domain.Entities.User>()
                .WithMany()
                .HasForeignKey(task => task.DeletedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TaskAPI.Domain.Entities.User>()
                .HasMany(user => user.Roles)
                .WithMany()
                .UsingEntity("UserRole");

            modelBuilder.Entity<TaskAPI.Domain.Entities.Role>()
                .Property(role => role.Name)
                .HasMaxLength(RoleRules.MaxRoleNameLength);

            modelBuilder.Entity<TaskAPI.Domain.Entities.Role>()
                .HasIndex(role => role.Name)
                .IsUnique();

            modelBuilder.Entity<TaskAPI.Domain.Entities.Role>()
                .HasMany(role => role.Permissions)
                .WithOne()
                .HasForeignKey(permission => permission.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TaskAPI.Domain.Entities.RolePermission>()
                .HasKey(permission => new { permission.RoleId, permission.Module });

            modelBuilder.Entity<TaskAPI.Domain.Entities.Role>().HasData(
                new { Id = RoleRules.AdminRoleId, Name = RoleRules.AdminRoleName, IsSystem = true, CreatedAt = RoleRules.SystemRolesCreatedAt },
                new { Id = RoleRules.DefaultRoleId, Name = RoleRules.DefaultRoleName, IsSystem = false, CreatedAt = RoleRules.SystemRolesCreatedAt });

            modelBuilder.Entity<TaskAPI.Domain.Entities.RolePermission>().HasData(
                new { RoleId = RoleRules.AdminRoleId, Module = AppModule.Projects, Level = PermissionLevel.Contributor },
                new { RoleId = RoleRules.AdminRoleId, Module = AppModule.Tasks, Level = PermissionLevel.View },
                new { RoleId = RoleRules.AdminRoleId, Module = AppModule.Users, Level = PermissionLevel.View },
                new { RoleId = RoleRules.AdminRoleId, Module = AppModule.Roles, Level = PermissionLevel.Contributor },
                new { RoleId = RoleRules.DefaultRoleId, Module = AppModule.Projects, Level = PermissionLevel.View },
                new { RoleId = RoleRules.DefaultRoleId, Module = AppModule.Tasks, Level = PermissionLevel.Contributor },
                new { RoleId = RoleRules.DefaultRoleId, Module = AppModule.Users, Level = PermissionLevel.None },
                new { RoleId = RoleRules.DefaultRoleId, Module = AppModule.Roles, Level = PermissionLevel.None });

            modelBuilder.Entity<TaskAPI.Domain.Entities.User>()
                .Property(user => user.Username)
                .HasMaxLength(AccountRules.MaxUsernameLength)
                .UseCollation("SQL_Latin1_General_CP1_CS_AS");

            modelBuilder.Entity<TaskAPI.Domain.Entities.User>()
                .HasIndex(user => user.Username)
                .IsUnique();

            // Oturumlar: her giriş ayrı yenileme belirteci (çoklu cihaz).
            modelBuilder.Entity<TaskAPI.Domain.Entities.UserSession>(session =>
            {
                session.Property(item => item.TokenHash).HasMaxLength(64).IsRequired();
                session.HasIndex(item => item.TokenHash).IsUnique();
                session.HasIndex(item => item.UserId);
                session.HasOne<TaskAPI.Domain.Entities.User>()
                    .WithMany()
                    .HasForeignKey(item => item.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<TaskAPI.Domain.Entities.Project>()
                .Property(project => project.Name)
                .HasMaxLength(ProjectRules.MaxNameLength)
                .UseCollation("SQL_Latin1_General_CP1_CS_AS");

            modelBuilder.Entity<TaskAPI.Domain.Entities.Project>()
                .Property(project => project.Description)
                .HasMaxLength(ProjectRules.MaxDescriptionLength);

            modelBuilder.Entity<TaskAPI.Domain.Entities.Project>()
                .HasOne<TaskAPI.Domain.Entities.User>()
                .WithMany()
                .HasForeignKey(project => project.ManagerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TaskAPI.Domain.Entities.Project>()
                .HasOne<TaskAPI.Domain.Entities.User>()
                .WithMany()
                .HasForeignKey(project => project.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TaskAPI.Domain.Entities.Project>()
                .HasIndex(project => new { project.ManagerId, project.Name });

            modelBuilder.Entity<TaskAPI.Domain.Entities.Project>()
                .HasIndex(project => project.OwnerId)
                .IsUnique()
                .HasFilter("[IsPersonal] = 1 AND [DeletedAt] IS NULL");

            modelBuilder.Entity<TaskAPI.Domain.Entities.ProjectMember>()
                .HasKey(member => new { member.ProjectId, member.UserId });

            modelBuilder.Entity<TaskAPI.Domain.Entities.ProjectMember>()
                .HasOne<TaskAPI.Domain.Entities.Project>()
                .WithMany()
                .HasForeignKey(member => member.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TaskAPI.Domain.Entities.ProjectMember>()
                .HasOne<TaskAPI.Domain.Entities.User>()
                .WithMany()
                .HasForeignKey(member => member.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TaskAPI.Domain.Entities.ProjectMember>()
                .HasIndex(member => member.UserId);

            modelBuilder.Entity<TaskAPI.Domain.Entities.ProjectMemberPermission>()
                .HasKey(permission => new { permission.ProjectId, permission.UserId, permission.Permission });

            modelBuilder.Entity<TaskAPI.Domain.Entities.ProjectMemberPermission>()
                .HasOne<TaskAPI.Domain.Entities.ProjectMember>()
                .WithMany()
                .HasForeignKey(permission => new { permission.ProjectId, permission.UserId })
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TaskAPI.Domain.Entities.ProjectMemberPermission>()
                .HasIndex(permission => permission.UserId);

            modelBuilder.Entity<TaskAPI.Domain.Entities.TaskCandidate>()
                .HasKey(candidate => new { candidate.TaskId, candidate.UserId });

            modelBuilder.Entity<TaskAPI.Domain.Entities.TaskCandidate>()
                .HasOne<TaskAPI.Domain.Entities.Task>()
                .WithMany()
                .HasForeignKey(candidate => candidate.TaskId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TaskAPI.Domain.Entities.TaskCandidate>()
                .HasOne<TaskAPI.Domain.Entities.User>()
                .WithMany()
                .HasForeignKey(candidate => candidate.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TaskAPI.Domain.Entities.TaskCandidate>()
                .HasIndex(candidate => candidate.UserId);

            // Görev yorumları: görev silinirse (fiziksel) yorumlar da gider.
            modelBuilder.Entity<TaskAPI.Domain.Entities.TaskComment>(comment =>
            {
                comment.Property(item => item.Body).HasMaxLength(CommentRules.MaxBodyLength).IsRequired();
                comment.HasIndex(item => new { item.TaskId, item.CreatedAt });
                comment.HasOne<TaskAPI.Domain.Entities.Task>()
                    .WithMany()
                    .HasForeignKey(item => item.TaskId)
                    .OnDelete(DeleteBehavior.Cascade);
                comment.HasOne<TaskAPI.Domain.Entities.User>()
                    .WithMany()
                    .HasForeignKey(item => item.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Proje etiketleri: proje içinde ad tekil.
            modelBuilder.Entity<TaskAPI.Domain.Entities.ProjectLabel>(label =>
            {
                label.Property(item => item.Name).HasMaxLength(LabelRules.MaxNameLength).IsRequired();
                label.Property(item => item.Color).HasMaxLength(7).IsRequired();
                label.HasIndex(item => new { item.ProjectId, item.Name }).IsUnique();
                label.HasOne<TaskAPI.Domain.Entities.Project>()
                    .WithMany()
                    .HasForeignKey(item => item.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Görev–etiket bağlantısı. Etiket tarafı NoAction (iki cascade yolu olmasın; silmede repository temizler).
            modelBuilder.Entity<TaskAPI.Domain.Entities.TaskLabel>(taskLabel =>
            {
                taskLabel.HasKey(item => new { item.TaskId, item.LabelId });
                taskLabel.HasIndex(item => item.LabelId);
                taskLabel.HasOne<TaskAPI.Domain.Entities.Task>()
                    .WithMany()
                    .HasForeignKey(item => item.TaskId)
                    .OnDelete(DeleteBehavior.Cascade);
                taskLabel.HasOne<TaskAPI.Domain.Entities.ProjectLabel>()
                    .WithMany()
                    .HasForeignKey(item => item.LabelId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // Görev ekleri: dosyanın kendisi diskte (App_Data/attachments), burada yalnız bilgisi.
            modelBuilder.Entity<TaskAPI.Domain.Entities.TaskAttachment>(attachment =>
            {
                attachment.Property(item => item.FileName).HasMaxLength(AttachmentRules.MaxFileNameLength).IsRequired();
                attachment.Property(item => item.StoredName).HasMaxLength(100).IsRequired();
                attachment.Property(item => item.ContentType).HasMaxLength(AttachmentRules.MaxContentTypeLength).IsRequired();
                attachment.HasIndex(item => item.TaskId);
                attachment.HasOne<TaskAPI.Domain.Entities.Task>()
                    .WithMany()
                    .HasForeignKey(item => item.TaskId)
                    .OnDelete(DeleteBehavior.Cascade);
                attachment.HasOne<TaskAPI.Domain.Entities.User>()
                    .WithMany()
                    .HasForeignKey(item => item.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Alt görevler (yapılacaklar maddeleri).
            modelBuilder.Entity<TaskAPI.Domain.Entities.SubTask>(subTask =>
            {
                subTask.Property(item => item.Title).HasMaxLength(SubTaskRules.MaxTitleLength).IsRequired();
                subTask.HasIndex(item => new { item.TaskId, item.Order });
                subTask.HasOne<TaskAPI.Domain.Entities.Task>()
                    .WithMany()
                    .HasForeignKey(item => item.TaskId)
                    .OnDelete(DeleteBehavior.Cascade);
                subTask.HasOne<TaskAPI.Domain.Entities.User>()
                    .WithMany()
                    .HasForeignKey(item => item.CreatedById)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}