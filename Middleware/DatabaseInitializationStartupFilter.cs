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

                    string adminPassword = DatabaseInitializer.ReadAdminPassword(services.GetRequiredService<IConfiguration>());
                    DatabaseInitializer initializer = services.GetRequiredService<DatabaseInitializer>();
                    initializer.EnsureAdminAsync(adminPassword).GetAwaiter().GetResult();
                    initializer.RemoveOtherAccountsAsync().GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    var logger = services.GetRequiredService<ILogger<DatabaseInitializationStartupFilter>>();
                    logger.LogCritical(ex, "The database could not be initialized; the app stops");
                    throw;
                }
            }
        }
    }

}
