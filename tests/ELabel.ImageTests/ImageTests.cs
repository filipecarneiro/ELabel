using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using System.Net;
using System.Text.RegularExpressions;

namespace ELabel.ImageTests
{
    /// <summary>
    /// Smoke tests of the published image: run with ELABEL_IMAGE=elabel:smoke after `docker build -t elabel:smoke .`; skipped without it.
    /// </summary>
    public partial class ImageTests : IClassFixture<ImageStack>
    {
        private const string LoginPath = "/Identity/Account/Login";

        private readonly ImageStack _stack;

        public ImageTests(ImageStack stack)
        {
            _stack = stack;
        }

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Theory]
        [InlineData("/healthz", HttpStatusCode.OK)]
        [InlineData(LoginPath, HttpStatusCode.OK)]
        [InlineData("/Identity/Account/Register", HttpStatusCode.NotFound)]
        [InlineData("/Admin/Product", HttpStatusCode.Redirect)]
        [InlineData("/l/NO-SUCH-LABEL", HttpStatusCode.NotFound)]
        [InlineData("/css/label.min.css", HttpStatusCode.OK)]
        [InlineData("/css/admin.css", HttpStatusCode.OK)]
        [InlineData("/lib/bootstrap/css/bootstrap.min.css", HttpStatusCode.OK)]
        [InlineData("/favicon.svg", HttpStatusCode.OK)]
        public async Task The_image_answers_as_a_deployment_should(string path, HttpStatusCode expected)
        {
            SkipWithoutImage();

            HttpResponseMessage response = await NewClient().GetAsync(path, Token);

            Assert.Equal(expected, response.StatusCode);
        }

        [Fact]
        public async Task The_admin_signs_in_with_the_configured_password()
        {
            SkipWithoutImage();
            HttpClient client = NewClient();
            string page = await client.GetStringAsync(LoginPath, Token);
            string antiforgery = AntiforgeryToken().Match(page).Groups[1].Value;

            HttpResponseMessage login = await client.PostAsync(LoginPath, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Username"] = "Admin",
                ["Input.Password"] = _stack.AdminPassword,
                ["__RequestVerificationToken"] = antiforgery
            }), Token);

            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Admin/Product", Token)).StatusCode);
        }

        [Fact]
        public async Task The_image_renders_a_label_as_pdf_a_with_its_embedded_fonts()
        {
            SkipWithoutImage();
            HttpClient client = NewClient();
            await SignInAsync(client);
            string form = await client.GetStringAsync("/Admin/Product/Create", Token);

            HttpResponseMessage created = await client.PostAsync("/Admin/Product/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = "Image PDF",
                ["Volume"] = "0.75",
                ["WineInformation.Category"] = "1",
                ["WineInformation.Alcohol"] = "12.5",
                ["__RequestVerificationToken"] = AntiforgeryToken().Match(form).Groups[1].Value
            }), Token);
            Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
            string id = created.Headers.Location!.OriginalString.Split('/')[^1];

            HttpResponseMessage pdf = await client.GetAsync($"/Admin/Product/Pdf/{id}?culture=el", Token);

            Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
            string content = System.Text.Encoding.Latin1.GetString(await pdf.Content.ReadAsByteArrayAsync(Token));
            Assert.StartsWith("%PDF-", content);
            Assert.Contains("<pdfaid:part>2</pdfaid:part>", content);
            Assert.Contains("<pdfaid:conformance>U</pdfaid:conformance>", content);
        }

        [Fact]
        public async Task The_image_is_stamped_with_a_version()
        {
            SkipWithoutImage();

            string page = await NewClient().GetStringAsync(LoginPath, Token);

            Assert.Matches(@"v\d+\.\d+\.\d+", page);
        }

        [Fact]
        public async Task Without_the_admin_password_the_app_stops_and_says_why()
        {
            SkipWithoutImage();
            await using IContainer app = _stack.AppContainer(withAdminPassword: false).Build();

            await app.StartAsync(Token);
            long exitCode = await app.GetExitCodeAsync(Token);

            (string stdout, string stderr) = await app.GetLogsAsync(ct: Token);
            Assert.NotEqual(0, exitCode);
            Assert.Contains("ELABEL_ADMIN_PASSWORD", stdout + stderr);
        }

        [Fact]
        public async Task With_an_admin_port_the_image_listens_on_both_and_keeps_the_admin_on_one()
        {
            SkipWithoutImage();
            await using IContainer app = _stack.AppContainer(withAdminPassword: true)
                .WithEnvironment("ELABEL_ADMIN_PORT", "8081")
                .WithEnvironment("ELABEL_PUBLIC_URL", "https://labels.example")
                .WithPortBinding(8080, assignRandomHostPort: true)
                .WithPortBinding(8081, assignRandomHostPort: true)
                .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request.ForPort(8080).ForPath("/healthz")))
                .Build();
            await app.StartAsync(Token);
            HttpClient publicClient = NewClient(new Uri($"http://{app.Hostname}:{app.GetMappedPublicPort(8080)}"));
            HttpClient adminClient = NewClient(new Uri($"http://{app.Hostname}:{app.GetMappedPublicPort(8081)}"));

            Assert.Equal(HttpStatusCode.OK, (await publicClient.GetAsync("/", Token)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await publicClient.GetAsync(LoginPath, Token)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync(LoginPath, Token)).StatusCode);
        }

        [Fact]
        public async Task The_app_logs_no_errors_while_serving()
        {
            SkipWithoutImage();
            await NewClient().GetAsync("/l/NO-SUCH-LABEL", Token);

            string logs = await _stack.AppLogsAsync();

            Assert.DoesNotMatch(new Regex("^(fail|crit):", RegexOptions.Multiline), logs);
        }

        private async Task SignInAsync(HttpClient client)
        {
            string page = await client.GetStringAsync(LoginPath, Token);
            HttpResponseMessage login = await client.PostAsync(LoginPath, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Username"] = "Admin",
                ["Input.Password"] = _stack.AdminPassword,
                ["__RequestVerificationToken"] = AntiforgeryToken().Match(page).Groups[1].Value
            }), Token);
            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        }

        private HttpClient NewClient() => NewClient(_stack.BaseAddress);

        private static HttpClient NewClient(Uri address)
        {
            HttpClientHandler handler = new() { AllowAutoRedirect = false };
            return new HttpClient(handler) { BaseAddress = address };
        }

        private static void SkipWithoutImage()
        {
            if (ImageStack.Image == null)
                Assert.Skip($"Set {ImageStack.ImageVariable} to the image to test, for example after `docker build -t elabel:smoke .`.");
        }

        [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
        private static partial Regex AntiforgeryToken();
    }
}
