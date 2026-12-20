using ELabel.Data;
using Microsoft.EntityFrameworkCore;

namespace ELabel.Middleware
{
    public class DatabaseInitializationStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return builder =>
            {
                next(builder);
                InitializeDatabase(builder);
            };
        }

        private static void InitializeDatabase(IApplicationBuilder app)
        {
            using (var scope = app.ApplicationServices.CreateScope())
            {
                var services = scope.ServiceProvider;

                try
                {
                    services.GetRequiredService<ApplicationDbContext>().Database.Migrate();

                    string adminPassword = Environment.GetEnvironmentVariable("ELABEL_ADMIN_PASSWORD") ?? "Admin";
                    services.GetRequiredService<DatabaseInitializer>().EnsureAdminAsync(adminPassword).GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    var logger = services.GetRequiredService<ILogger<DatabaseInitializationStartupFilter>>();
                    logger.LogError(ex, "An error occurred while initializing the database.");
                }
            }
        }
    }

}
