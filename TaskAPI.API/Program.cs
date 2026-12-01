using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TaskAPI.API;
using TaskAPI.API.Hubs;
using TaskAPI.Core.Middleware;
using TaskAPI.DataAccess.Context;
using TaskAPI.DataAccess.Initialization;
using TaskAPI.Domain.Interfaces;

public partial class Program
{
    private static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddDependencies(builder.Configuration);

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            // Docker'da veritabanı boş başlar: açılışta bekleyen migration'lar uygulanır (Database:MigrateOnStartup).
            if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
                scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();

            scope.ServiceProvider
                .GetRequiredService<IPepperKeyProvider>()
                .GetKey("key");

            scope.ServiceProvider
                .GetRequiredService<AdminSeeder>()
                .Seed();

            // Görev numaraları ve commit ↔ görev bağları eksikse tamamlanır.
            scope.ServiceProvider
                .GetRequiredService<DataBackfill>()
                .Run();
        }

        // nginx arkasında: gerçek istemci adresi ve şema X-Forwarded-* başlıklarından okunur.
        if (app.Configuration.GetValue<bool>("Hosting:BehindProxy"))
        {
            var forwarded = new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
            };
            forwarded.KnownIPNetworks.Clear();
            forwarded.KnownProxies.Clear();
            app.UseForwardedHeaders(forwarded);
        }

        app.UseMiddleware<ErrorHandler>();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        // Konteynerde TLS'yi önündeki sunucu (nginx) yapar; HTTPS yönlendirmesi kapatılabilir.
        if (app.Configuration.GetValue("Hosting:HttpsRedirection", true))
            app.UseHttpsRedirection();

        app.UseRouting();

        // Geliştirmede Vite (5173) farklı adresten çağırır; Docker'da nginx aynı adresten sunduğu için CORS gerekmez.
        if (app.Environment.IsDevelopment() || app.Configuration.GetSection("Cors:Origins").Exists())
        {
            app.UseCors("ReactDevelopment");
        }

        app.UseAuthentication();
        app.UseMiddleware<CurrentUserMiddleware>();
        app.UseMiddleware<CultureMiddleware>();
        app.UseAuthorization();

        app.MapControllers();
        app.MapHub<NotificationHub>("/hubs/notifications");

        app.Run();
    }
}