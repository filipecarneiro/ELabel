using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.MsSql;

namespace ELabel.IntegrationTests
{
    /// <summary>
    /// The app as deployed (Production environment) over a SQL Server in a container, shared by the tests of the collection.
    /// </summary>
    public sealed class ELabelFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        public const string AdminPassword = "Integration-Test-Admin1";

        // The image the compose sample runs, so migrations are tested against the same server.
        private readonly MsSqlContainer _database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU19-ubuntu-22.04").Build();

        public async ValueTask InitializeAsync()
        {
            await _database.StartAsync(TestContext.Current.CancellationToken);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:DefaultConnection", _database.GetConnectionString().Replace("Database=master", "Database=elabel"));
            builder.UseSetting("ADMIN_PASSWORD", AdminPassword);
            builder.UseSetting("Producer:Name", "Integration Winery");
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            await _database.DisposeAsync();
        }
    }

    [CollectionDefinition(Name)]
    public sealed class ELabelCollection : ICollectionFixture<ELabelFactory>
    {
        public const string Name = "ELabel app";
    }
}
