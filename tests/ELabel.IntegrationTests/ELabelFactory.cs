using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using Testcontainers.MsSql;

namespace ELabel.IntegrationTests
{
    /// <summary>
    /// The app as deployed (Production environment) over a SQL Server in a container, shared by the tests of the collection.
    /// </summary>
    public sealed class ELabelFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        public const string AdminPassword = "Integration-Test-Admin1";

        /// <summary>Test-only header that gives a client its own remote address, as the test server has none.</summary>
        public const string ClientAddressHeader = "X-Test-Client-Address";

        private int _clients;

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
            builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, ClientAddressStartupFilter>());
        }

        /// <summary>
        /// A client with an address of its own, so the per-address login limit counts each test as a client
        /// instead of the whole suite as one.
        /// </summary>
        public HttpClient NewClient(WebApplicationFactory<Program>? factory = null)
        {
            HttpClient client = (factory ?? this).CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            int number = Interlocked.Increment(ref _clients);
            client.DefaultRequestHeaders.Add(ClientAddressHeader, new IPAddress([10, 0, (byte)(number >> 8), (byte)number]).ToString());
            return client;
        }

        private sealed class ClientAddressStartupFilter : IStartupFilter
        {
            public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
            {
                app.Use(async (context, nextMiddleware) =>
                {
                    if (IPAddress.TryParse(context.Request.Headers[ClientAddressHeader], out IPAddress? address))
                        context.Connection.RemoteIpAddress = address;
                    await nextMiddleware(context);
                });
                next(app);
            };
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
