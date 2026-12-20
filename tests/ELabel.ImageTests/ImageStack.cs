using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;
using System.Security.Cryptography;
using Testcontainers.MsSql;

namespace ELabel.ImageTests
{
    /// <summary>
    /// The image named by ELABEL_IMAGE next to SQL Server on one network, as the compose sample runs them.
    /// </summary>
    public sealed class ImageStack : IAsyncLifetime
    {
        public const string ImageVariable = "ELABEL_IMAGE";

        private const string DatabaseAlias = "elabel_db";

        public static readonly string? Image = Environment.GetEnvironmentVariable(ImageVariable);

        public string AdminPassword { get; } = NewPassword();

        private readonly string _saPassword = NewPassword();

        private INetwork? _network;
        private MsSqlContainer? _database;
        private IContainer? _app;

        public Uri BaseAddress { get; private set; } = new("http://localhost");

        public async ValueTask InitializeAsync()
        {
            if (Image == null)
                return;

            CancellationToken token = TestContext.Current.CancellationToken;
            _network = new NetworkBuilder().Build();
            _database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU19-ubuntu-22.04")
                .WithPassword(_saPassword)
                .WithNetwork(_network)
                .WithNetworkAliases(DatabaseAlias)
                .Build();
            await _database.StartAsync(token);

            _app = AppContainer(withAdminPassword: true)
                .WithPortBinding(8080, assignRandomHostPort: true)
                .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request.ForPort(8080).ForPath("/healthz")))
                .Build();
            await _app.StartAsync(token);

            BaseAddress = new Uri($"http://{_app.Hostname}:{_app.GetMappedPublicPort(8080)}");
        }

        public ContainerBuilder AppContainer(bool withAdminPassword)
        {
            ContainerBuilder builder = new ContainerBuilder(Image!)
                .WithNetwork(_network!)
                .WithEnvironment("ConnectionStrings__DefaultConnection", $"Server={DatabaseAlias};Database=elabel;User id=sa;Password={_saPassword};Trust Server Certificate=true")
                .WithEnvironment("Producer__Name", "Image Test Winery");

            return withAdminPassword ? builder.WithEnvironment("ELABEL_ADMIN_PASSWORD", AdminPassword) : builder;
        }

        public async Task<string> AppLogsAsync()
        {
            (string stdout, string stderr) = await _app!.GetLogsAsync(ct: TestContext.Current.CancellationToken);
            return stdout + stderr;
        }

        public async ValueTask DisposeAsync()
        {
            if (_app != null)
                await _app.DisposeAsync();
            if (_database != null)
                await _database.DisposeAsync();
            if (_network != null)
                await _network.DisposeAsync();
        }

        private static string NewPassword() => $"Image-{Convert.ToHexString(RandomNumberGenerator.GetBytes(12))}-a1";
    }
}
