using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskAPI.API.Hubs;
using TaskAPI.API.Storage;
using TaskAPI.Core.Exceptions;
using TaskAPI.Core.Helpers;
using TaskAPI.DataAccess.Configurations;
using TaskAPI.DataAccess.Context;
using TaskAPI.DataAccess.Initialization;
using TaskAPI.DataAccess.Repositories;
using TaskAPI.DataAccess.External;
using TaskAPI.API.Background;
using TaskAPI.Domain.Interfaces;
using TaskAPI.Service.Services;

namespace TaskAPI.API
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddDependencies(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // Model bağlama hataları (ör. sınırı aşan dosya) da standart hata zarfıyla döner.
            services.AddControllers().ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var messages = context.ModelState.Values.SelectMany(entry => entry.Errors).Select(error => error.ErrorMessage).ToList();
                    var tooLarge = messages.Any(message => message.Contains("too large", StringComparison.OrdinalIgnoreCase) || message.Contains("limit", StringComparison.OrdinalIgnoreCase) && message.Contains("exceeded", StringComparison.OrdinalIgnoreCase));
                    var status = tooLarge ? StatusCodes.Status413PayloadTooLarge : StatusCodes.Status400BadRequest;
                    var error = new TaskAPI.Domain.Models.ErrorModel(
                        tooLarge ? ErrorCodes.PayloadTooLarge : ErrorCodes.BadRequest,
                        tooLarge ? "The request is too large." : messages.FirstOrDefault(message => message.Length > 0) ?? "The request is invalid.",
                        status)
                    {
                        CorrelationId = context.HttpContext.TraceIdentifier
                    };

                    return new ObjectResult(new TaskAPI.Domain.Models.ResponseModel<object> { Success = false, Result = null, Error = error }) { StatusCode = status };
                };
            });
            services.AddOpenApi(options =>
            {
                options.AddOperationTransformer((operation, context, cancellationToken) => System.Threading.Tasks.Task.CompletedTask);
            });

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

            services.AddScoped<ITaskRepository, TaskRepository>();
            services.AddScoped<ITaskService, TaskService>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<IRoleRepository, RoleRepository>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<IUserService, UserService>();
            services.AddSingleton<IAvatarStore, FileAvatarStore>();
            services.AddScoped<ISourceRepository, SourceRepository>();
            services.AddScoped<ISourceService, SourceService>();
            services.AddScoped<ISourceSyncRunner, SourceSyncRunner>();
            services.AddSingleton<ISecretProtector, SecretProtector>();
            services.AddMemoryCache();
            // Kaynaklar GitHub'dadır; webhook ve zamanlayıcı yeni commit'leri arka planda alır.
            services.AddHttpClient<IGitHubClient, GitHubClient>(client => client.Timeout = TimeSpan.FromSeconds(60));
            services.AddSingleton<SourceSyncQueue>();
            services.AddSingleton<ISourceSyncQueue>(provider => provider.GetRequiredService<SourceSyncQueue>());
            services.AddHostedService<SourceSyncWorker>();
            services.AddScoped<IProjectRepository, ProjectRepository>();
            services.AddScoped<IProjectService, ProjectService>();
            services.AddScoped<IProjectColumnRepository, ProjectColumnRepository>();
            services.AddScoped<IProjectSummaryRepository, ProjectSummaryRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<ICommentRepository, CommentRepository>();
            services.AddScoped<ICommentService, CommentService>();
            services.AddScoped<ILabelRepository, LabelRepository>();
            services.AddScoped<ILabelService, LabelService>();
            services.AddScoped<IAttachmentRepository, AttachmentRepository>();
            services.AddScoped<IAttachmentService, AttachmentService>();
            services.AddSingleton<IAttachmentStore, FileAttachmentStore>();
            services.AddScoped<ISubTaskRepository, SubTaskRepository>();
            services.AddScoped<ISubTaskService, SubTaskService>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<INotificationPublisher, SignalRNotificationPublisher>();
            services.AddSignalR();
            services.AddScoped<JwtHelper>();
            services.AddSingleton<IPepperKeyProvider, KeyHelper>();
            services.AddScoped<IPasswordHasher, PasswordHasher>();
            services.AddScoped<AdminSeeder>();
            services.AddScoped<DataBackfill>();
            services.AddHttpContextAccessor();
            services.AddAutoMapper(configuration => { }, typeof(MappingProfile));
            services.AddJwtAuthentication(configuration);
            services.AddCors(options =>
            {
                options.AddPolicy("ReactDevelopment", policy =>
                {
                    // İzinli adresler Cors:Origins'ten okunur; yoksa geliştirme adresi.
                    var origins = configuration.GetSection("Cors:Origins").Get<string[]>();
                    policy.WithOrigins(origins is { Length: > 0 } ? origins : ["http://localhost:5173"])
                        .WithMethods("GET", "POST", "PUT", "DELETE")
                        .WithHeaders("Content-Type", "Authorization", "X-TaskAPI-Request", "X-Requested-With", "X-SignalR-User-Agent")
                        .WithExposedHeaders("Content-Disposition")
                        .AllowCredentials();
                });
            });
            return services;
        }
    }
}
