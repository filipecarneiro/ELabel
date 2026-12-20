using ELabel.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ELabel.Tests
{
    public class HealthCheckTests : IDisposable
    {
        private readonly TestDatabase _database = new();

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact]
        public async Task A_reachable_database_is_healthy()
        {
            using ApplicationDbContext context = _database.CreateContext();

            HealthCheckResult result = await new DatabaseHealthCheck(context).CheckHealthAsync(new HealthCheckContext(), Token);

            Assert.Equal(HealthStatus.Healthy, result.Status);
        }

        [Fact]
        public async Task An_unreachable_database_is_unhealthy()
        {
            string missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "elabel.db");
            DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite($"Data Source={missing};Mode=ReadOnly")
                .Options;
            using ApplicationDbContext context = new(options, new HttpContextAccessor());

            HealthCheckResult result = await new DatabaseHealthCheck(context).CheckHealthAsync(new HealthCheckContext(), Token);

            Assert.Equal(HealthStatus.Unhealthy, result.Status);
        }

        [Fact]
        public void The_compose_sample_starts_the_app_once_the_database_is_healthy()
        {
            string compose = File.ReadAllText(Path.Combine(PipelineTests.RepositoryRoot(), "docker-compose.yml"));

            Assert.Contains("condition: service_healthy", compose);
            Assert.Contains("healthcheck:", compose);
        }

        public void Dispose() => _database.Dispose();
    }
}
