using ELabel.Data;
using ELabel.Mappings;
using ELabel.Middleware;
using ELabel.Models;
using ELabel.Turnstile;
using Ganss.Excel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.RegularExpressions;

namespace ELabel.IntegrationTests
{
    [Collection(ELabelCollection.Name)]
    public partial class HttpTests
    {
        private const string LoginPath = "/Identity/Account/Login";

        private readonly ELabelFactory _factory;

        public HttpTests(ELabelFactory factory)
        {
            _factory = factory;
        }

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact]
        public async Task The_app_is_healthy_once_it_reaches_the_database()
        {
            HttpResponseMessage response = await NewClient().GetAsync("/healthz", Token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Theory]
        [InlineData("/Identity/Account/Register")]
        [InlineData("/Identity/Account/Manage")]
        [InlineData("/Identity/Account/LoginWith2fa")]
        [InlineData("/DatabaseInitialization/InitializeDatabase")]
        public async Task Pages_that_were_open_to_anyone_are_gone(string path)
        {
            HttpResponseMessage response = await NewClient().GetAsync(path, Token);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task A_mistyped_address_is_a_404_for_visitors()
        {
            HttpResponseMessage response = await NewClient().GetAsync("/lable/QT-RES-22", Token);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Theory]
        [InlineData("/Admin/Product")]
        [InlineData("/Admin/Ingredient/Create")]
        [InlineData("/Admin/Product/Export")]
        [InlineData("/Admin/Product/Pdf/00000000-0000-0000-0000-000000000001?culture=pt")]
        [InlineData("/Home/Info")]
        public async Task The_admin_needs_a_signed_in_user(string path)
        {
            HttpResponseMessage response = await NewClient().GetAsync(path, Token);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.StartsWith(LoginPath, response.Headers.Location!.PathAndQuery);
        }

        [Fact]
        public async Task The_admin_signs_in_and_reaches_the_admin()
        {
            HttpClient client = NewClient();

            HttpResponseMessage login = await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);

            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Admin/Product", Token)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Home/Info", Token)).StatusCode);
        }

        [Theory]
        [InlineData("/")]
        [InlineData("/Home/Privacy")]
        public async Task The_home_pages_are_public(string path)
        {
            HttpResponseMessage response = await NewClient().GetAsync(path, Token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task The_admin_shows_a_product_with_nutrition_ingredients_and_certifications()
        {
            Product product = await AddProductAsync("HTTP-DETAILS-40", nutrition: new NutritionInformation { Energy = new Energy(73f), CarbohydrateTotal = 0.3f, CarbohydrateSugar = 0.3f }, certifications: new Certifications { Organic = true });
            HttpClient client = NewClient();
            await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);

            HttpResponseMessage response = await client.GetAsync($"/Admin/Product/Details/{product.Id}", Token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            string page = await response.Content.ReadAsStringAsync(Token);
            Assert.Equal(24, Regex.Count(page, $"href=\"/Admin/Product/Pdf/{product.Id}\\?culture=[a-z]{{2}}\""));
            Assert.Single(Regex.Matches(page, $"href=\"/Admin/Product/Edit/{product.Id}\""));
            Assert.DoesNotContain("class=\"dropdown-item\" href=\"/Admin/Product/Details/", page);
        }

        [Fact]
        public async Task The_product_details_show_the_product_title_not_the_page_title()
        {
            Product product = await AddProductAsync("HTTP-TITLE-42", wine: new WineInformation { Vintage = 2024 });
            HttpClient client = NewClient();
            await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);

            string page = await client.GetStringAsync($"/Admin/Product/Details/{product.Id}", Token);

            Assert.Matches($"<dt[^>]*>Title</dt><dd[^>]*>{Regex.Escape(product.Name)} 2024</dd>", page);
        }

        [Fact]
        public async Task The_product_form_marks_its_required_fields_and_those_a_condition_requires()
        {
            Product product = await AddProductAsync("HTTP-REQUIRED-25", configure: product =>
                product.PackagingOperator = new PackagingOperator { Role = PackagingOperatorRole.Manufacturer, Name = "Bottles", Address = "Leiria" });
            HttpClient client = NewClient();
            await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);

            string page = await (await client.GetAsync($"/Admin/Product/Edit/{product.Id}", Token)).Content.ReadAsStringAsync(Token);

            Assert.Matches("<label class=\"form-label mb-0\" for=\"Name\">Name<span aria-hidden=\"true\" class=\"required-mark text-danger ms-1\">\\*</span></label>", page);
            Assert.Matches("<input[^>]*aria-required=\"true\"[^>]*id=\"Name\"", page);
            Assert.Contains("for=\"PackagingOperator_Address\">Postal address<span aria-hidden=\"true\" class=\"required-mark text-danger ms-1\">*</span>", page);
            Assert.Contains("for=\"PackagingOperator_TradeName\">Registered trade name or trademark<span aria-hidden=\"true\" class=\"required-mark text-danger ms-1 d-none\">*</span>", page);
            Assert.Contains("data-val-requiredif-groups=\"[[{&quot;property&quot;:&quot;Role&quot;,&quot;operator&quot;:&quot;equals&quot;,&quot;values&quot;:[&quot;2&quot;]}]]\"", page);
            Assert.Contains("for=\"WineInformation_Category\">Category<span aria-hidden=\"true\" class=\"required-mark text-danger ms-1\">*</span>", page);
            Assert.Matches("<select[^>]*data-val-compulsory-none=\"0\"[^>]*id=\"FoodBusinessOperator_Type\"", page);
            Assert.Contains("data-required-counter", page);
            Assert.Contains("/js/required-fields.js", page);
        }

        [Fact]
        public async Task The_product_form_puts_its_fields_in_cards_with_units_and_described_help()
        {
            Product product = await AddProductAsync("HTTP-FORM-41");
            HttpClient client = NewClient();
            await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);

            HttpResponseMessage response = await client.GetAsync($"/Admin/Product/Edit/{product.Id}", Token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            string page = await response.Content.ReadAsStringAsync(Token);
            Assert.DoesNotMatch("<(form-field|display-field|admin-section|page-header)[\\s>]", page);
            Assert.Equal(10, Regex.Count(page, "<section [^>]*class=\"card mb-4 admin-section\""));
            Assert.Matches("<input[^>]*aria-describedby=\"Volume-help\"[^>]*id=\"Volume\"|<input[^>]*id=\"Volume\"[^>]*aria-describedby=\"Volume-help\"", page);
            Assert.Contains("id=\"Volume-help\"", page);
            Assert.Matches("id=\"Volume\"[^>]*>\\s*<span class=\"input-group-text\">l</span>", page);
            Assert.Matches("<select[^>]*id=\"Logistics_Country\"[^>]*>\\s*<option value=\"\">\\(none\\)</option>\\s*<optgroup label=\"Member States\">\\s*<option value=\"AT\">Austria \\(AT\\)</option>", page);
            Assert.Matches("<select[^>]*id=\"FoodBusinessOperator_BottlingCountry\"[^>]*>\\s*<option value=\"\">\\(none\\)</option>\\s*<option value=\"AT\">Austria \\(AT\\)</option>", page);
            Match nav = Regex.Match(page, "<nav [^>]*id=\"section-nav\"[^>]*>(.*?)</nav>", RegexOptions.Singleline);
            Assert.True(nav.Success);
            Assert.Equal(10, Regex.Count(nav.Groups[1].Value, "<a class=\"nav-link text-nowrap\" href=\"#[a-z]+\">"));
            Assert.Matches("data-shown-by=\"PackagingOperator_SameAsOperator\" data-shown-for=\"false\"", page);
            Assert.Contains("href=\"#nutrition\">Nutrition information</a>", nav.Groups[1].Value);
            Assert.Equal(10, Regex.Matches(page, "<div class=\"card-header[^\"]*\">.*?</div>", RegexOptions.Singleline).Count(header => header.Value.Contains("<p ")));
            Assert.Matches("<p class=\"small text-body-secondary mb-0 mt-1\">[^<]*<a href=\"https://eur-lex\\.europa\\.eu/legal-content/EN/TXT/\\?uri=CELEX:02013R1308-20260818#art_119\" rel=\"noopener\" target=\"_blank\">Article 119\\(1\\) of Regulation \\(EU\\) No 1308/2013</a>", page);
            Assert.Matches("data-bs-content=\"[^\"]*&lt;a href=&quot;https://eur-lex\\.europa\\.eu/[^\"]*#art_46&quot;[^\"]*\" data-bs-html=\"true\"", page);
            Assert.DoesNotMatch("<input(?=[^>]*id=\"NutritionInformation_labAnalysis_Alcohol\")[^>]*value=\"0\"", page);
            Assert.Matches("<button id=\"button-update-energy\"[^>]*disabled", page);
            Assert.Matches("id=\"calculateEnergyModal\"[^>]*data-kcal-organic-acid=\"3\"[^>]*data-kj-organic-acid=\"13\"", page);
            Assert.Matches("<input(?=[^>]*id=\"NutritionInformation_labAnalysis_ResidualSugar\")[^>]*data-val=\"false\"", page);
            Assert.Matches("<input(?=[^>]*id=\"NutritionInformation_PortionVolume\")[^>]*data-val-range-min=\"1\"", page);
        }

        [Fact]
        public async Task A_rejected_import_lists_each_error_under_a_lead()
        {
            Product incomplete = new() { Id = Guid.NewGuid(), Name = "Import incompleto", Kind = ProductKind.Wine, PackagingGases = PackagingGases.None, CreatedOn = DateTime.UtcNow, UpdatedOn = DateTime.UtcNow, WineInformation = new(), NutritionInformation = new(), ResponsibleConsumption = new(), Certifications = new(), FoodBusinessOperator = new(), PackagingOperator = new(), Logistics = new() { Sku = "HTTP-IMPORT-46" }, Portability = new(), CreatedBy = "test", UpdatedBy = "test" };
            using MemoryStream file = new();
            new ExcelMapper().Save(file, [incomplete.ToExcelDto()], "Products");
            HttpClient client = NewClient();
            await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);
            string importPage = await client.GetStringAsync("/Admin/Product/Import", Token);
            using MultipartFormDataContent form = new()
            {
                { new StringContent(AntiforgeryToken().Match(importPage).Groups[1].Value), "__RequestVerificationToken" },
                { new ByteArrayContent(file.ToArray()), "File", "products.xlsx" },
            };

            HttpResponseMessage response = await client.PostAsync("/Admin/Product/Import", form, Token);
            string page = await response.Content.ReadAsStringAsync(Token);

            Assert.Contains("<p class=\"fw-semibold mb-2\">Nothing was imported. Fix these rows and upload the file again.</p>", page);
            Assert.Equal(5, Regex.Count(page, "<li>Row 2 \\(&#x27;Import incompleto&#x27;\\): "));
            Assert.Contains("5 errors to fix", page);
        }

        [Fact]
        public async Task An_action_says_what_it_did_on_the_next_page_only()
        {
            Product product = await AddProductAsync("HTTP-TOAST-43");
            HttpClient client = NewClient();
            await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);
            string details = await client.GetStringAsync($"/Admin/Product/Details/{product.Id}", Token);
            FormUrlEncodedContent form = new(new Dictionary<string, string> { ["__RequestVerificationToken"] = AntiforgeryToken().Match(details).Groups[1].Value });

            HttpResponseMessage duplicate = await client.PostAsync($"/Admin/Product/Duplicate/{product.Id}", form, Token);

            Assert.Equal(HttpStatusCode.Redirect, duplicate.StatusCode);
            Uri copy = duplicate.Headers.Location!;
            string next = await client.GetStringAsync(copy, Token);
            Assert.Matches($"id=\"status-toast\"[^>]*role=\"status\".*Duplicated &#x27;{Regex.Escape(product.Name)}&#x27;", next.ReplaceLineEndings(" "));
            Assert.DoesNotContain("status-toast", await client.GetStringAsync(copy, Token));

            using IServiceScope scope = _factory.Services.CreateScope();
            ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Guid copyId = Guid.Parse(copy.OriginalString.Split('/').Last());
            await context.Product.Where(p => p.Id == copyId).ExecuteDeleteAsync(Token);
        }

        [Fact]
        public async Task The_ingredient_pages_show_its_e_number_its_translations_and_the_products_that_keep_it()
        {
            Product product = await AddProductAsync("HTTP-INGREDIENT-44");
            Ingredient ingredient = new() { Id = Guid.NewGuid(), Name = "Integration emulsifier 44", Category = IngredientCategory.Stabiliser, ENumber = 471, Allergen = false, Custom = true, LocalizableStrings = new() { Portuguese = "Emulsionante 44" } };
            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                context.Ingredient.Add(ingredient);
                context.ProductIngredient.Add(new ProductIngredient { Id = Guid.NewGuid(), ProductId = product.Id, IngredientId = ingredient.Id });
                await context.SaveChangesAsync(Token);
            }
            HttpClient client = NewClient();
            await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);

            string details = await client.GetStringAsync($"/Admin/Ingredient/Details/{ingredient.Id}", Token);
            string delete = await client.GetStringAsync($"/Admin/Ingredient/Delete/{ingredient.Id}", Token);

            Assert.Matches("<dt[^>]*>E number</dt><dd[^>]*>E471</dd>", details);
            Assert.Matches("<dt[^>]*>Translated</dt><dd[^>]*>1 of 24 languages</dd>", details);
            Assert.Matches("<dt[^>]*>Portuguese</dt><dd[^>]*>Emulsionante 44</dd>", details);
            Assert.DoesNotContain("Not set", details);
            Assert.Contains($"href=\"/Admin/Product/Edit/{product.Id}#ingredients\">{product.Name}</a>", delete);

            string customOnly = await client.GetStringAsync("/Admin/Ingredient?filterText=Custom", Token);
            Assert.Matches($"href=\"/Admin/Ingredient/Details/{ingredient.Id}\">{ingredient.Name}</a><span class=\"badge[^\"]*\"[^>]*>Custom</span>", customOnly);
            Assert.Contains("href=\"/Admin/Ingredient?filterText=Custom\"", customOnly);
        }

        [Fact]
        public async Task The_admin_downloads_the_label_as_pdf_a_in_the_chosen_language()
        {
            Product product = await AddProductAsync("HTTP-PDF-38", country: "PT");
            HttpClient client = NewClient();
            await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);

            HttpResponseMessage response = await client.GetAsync($"/Admin/Product/Pdf/{product.Id}?culture=pt", Token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal("open-e-label-http-pdf-38-pt.pdf", response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName);
            string pdf = System.Text.Encoding.Latin1.GetString(await response.Content.ReadAsByteArrayAsync(Token));
            Assert.StartsWith("%PDF-", pdf);
            Assert.Contains("<pdfaid:part>2</pdfaid:part>", pdf);
            Assert.Contains("<pdfaid:conformance>U</pdfaid:conformance>", pdf);
        }

        [Theory]
        [InlineData("")]
        [InlineData("?culture=lb")]
        public async Task A_pdf_in_a_language_the_app_does_not_offer_is_refused(string query)
        {
            Product product = await AddProductAsync("HTTP-PDF-39");
            HttpClient client = NewClient();
            await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);

            HttpResponseMessage response = await client.GetAsync($"/Admin/Product/Pdf/{product.Id}{query}", Token);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task A_return_url_to_another_site_falls_back_to_the_admin()
        {
            HttpResponseMessage login = await PostLoginAsync(NewClient(), DatabaseInitializer.AdminName, ELabelFactory.AdminPassword, "https://evil.example/");

            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
            Assert.Equal("/Admin/", login.Headers.Location!.OriginalString);
        }

        [Fact]
        public async Task A_failed_login_never_writes_the_password_back_into_the_page()
        {
            const string password = "Never-Echoed-Password1";

            HttpResponseMessage response = await PostLoginAsync(NewClient(), "nobody-signs-in-here", password);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            string page = await response.Content.ReadAsStringAsync(Token);
            Assert.Contains("Invalid login attempt", page);
            Assert.DoesNotContain(password, page);
            Assert.Matches("<input[^>]*type=\"password\"", page);
        }

        [Fact]
        public async Task Repeated_wrong_passwords_lock_the_account()
        {
            const string userName = "locked-user";
            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                UserManager<IdentityUser> users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
                await users.CreateAsync(new IdentityUser { UserName = userName }, "Locked-User-Password1");
            }

            HttpClient client = NewClient();
            string token = await GetLoginTokenAsync(client);
            for (int attempt = 0; attempt < IdentitySetup.MaxFailedLoginAttempts; attempt++)
                await PostLoginAsync(client, token, userName, "wrong-Password1", null);

            HttpResponseMessage locked = await PostLoginAsync(client, token, userName, "Locked-User-Password1", null);

            Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
            Assert.Contains("Too many failed attempts", await locked.Content.ReadAsStringAsync(Token));
        }

        [Fact]
        public async Task Each_failed_login_is_logged_with_the_address_and_never_the_name()
        {
            const string userName = "logged-user";
            using RecordingLoggerProvider log = new();
            WebApplicationFactory<Program> app = _factory.WithWebHostBuilder(host => host.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(log)));
            HttpClient client = _factory.NewClient(app);
            string address = client.DefaultRequestHeaders.GetValues(ELabelFactory.ClientAddressHeader).Single();
            string token = await GetLoginTokenAsync(client);
            using (IServiceScope scope = app.Services.CreateScope())
                await scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>().CreateAsync(new IdentityUser { UserName = userName }, "Logged-User-Password1");

            await PostLoginAsync(client, token, "nobody-at-all", "wrong-Password1", null);
            for (int attempt = 0; attempt <= IdentitySetup.MaxFailedLoginAttempts; attempt++)
                await PostLoginAsync(client, token, userName, "wrong-Password1", null);

            string[] failures = [.. log.Entries.Where(entry => entry.Level == LogLevel.Warning && entry.Message.StartsWith("Login from")).Select(entry => entry.Message)];
            string wrong = $"Login from {address} failed: wrong username or password";
            string locked = $"Login from {address} failed: the account is locked out";
            // The attempt that reaches the limit already finds the account locked.
            Assert.Equal([.. Enumerable.Repeat(wrong, IdentitySetup.MaxFailedLoginAttempts), locked, locked], failures);
            Assert.DoesNotContain(log.Entries, entry => entry.Message.Contains(userName) || entry.Message.Contains("nobody-at-all") || entry.Message.Contains("wrong-Password1"));
        }

        [Fact]
        public async Task Without_turnstile_the_login_page_loads_nothing_from_cloudflare()
        {
            Assert.DoesNotContain("turnstile", await NewClient().GetStringAsync(LoginPath, Token), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task With_turnstile_the_login_page_shows_the_widget_and_its_policy_allows_it()
        {
            HttpResponseMessage response = await _factory.NewClient(AppWithTurnstile(HttpStatusCode.OK, "{}")).GetAsync(LoginPath, Token);

            string page = await response.Content.ReadAsStringAsync(Token);
            Assert.Contains("data-sitekey=\"test-site-key\"", page);
            Assert.DoesNotContain("test-secret-key", page);
            Assert.Equal(SecurityHeadersExtensions.LoginContentSecurityPolicy(withTurnstile: true), response.Headers.GetValues("Content-Security-Policy").Single());
        }

        [Theory]
        [InlineData(HttpStatusCode.OK, """{"success":true}""", null)]
        [InlineData(HttpStatusCode.OK, """{"success":false,"error-codes":["invalid-input-response"]}""", "Complete the verification below")]
        [InlineData(HttpStatusCode.BadGateway, "<html></html>", "The verification service is not available")]
        public async Task With_turnstile_the_right_password_enters_only_when_cloudflare_agrees(HttpStatusCode status, string answer, string? error)
        {
            HttpClient client = _factory.NewClient(AppWithTurnstile(status, answer));

            HttpResponseMessage login = await PostLoginWithTurnstileAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);

            Assert.Equal(error == null ? HttpStatusCode.Redirect : HttpStatusCode.OK, login.StatusCode);
            if (error != null)
                Assert.Contains(error, await login.Content.ReadAsStringAsync(Token));
        }

        [Fact]
        public async Task Logins_that_fail_turnstile_do_not_lock_the_account()
        {
            const string userName = "turnstile-user";
            WebApplicationFactory<Program> app = AppWithTurnstile(HttpStatusCode.OK, """{"success":false,"error-codes":["invalid-input-response"]}""");
            using IServiceScope scope = app.Services.CreateScope();
            UserManager<IdentityUser> users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            IdentityUser user = new() { UserName = userName };
            await users.CreateAsync(user, "Turnstile-User-Password1");
            HttpClient client = _factory.NewClient(app);

            for (int attempt = 0; attempt <= IdentitySetup.MaxFailedLoginAttempts; attempt++)
                await PostLoginWithTurnstileAsync(client, userName, "wrong-Password1");

            using IServiceScope check = app.Services.CreateScope();
            UserManager<IdentityUser> checkUsers = check.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            Assert.Equal(0, await checkUsers.GetAccessFailedCountAsync((await checkUsers.FindByNameAsync(userName))!));
        }

        private WebApplicationFactory<Program> AppWithTurnstile(HttpStatusCode status, string answer) => _factory.WithWebHostBuilder(host => host
            .UseSetting("TURNSTILE_SITE_KEY", "test-site-key")
            .UseSetting("TURNSTILE_SECRET_KEY", "test-secret-key")
            .ConfigureTestServices(services => services.AddHttpClient<TurnstileVerifier>().ConfigurePrimaryHttpMessageHandler(() => new FakeCloudflare(status, answer))));

        private static async Task<HttpResponseMessage> PostLoginWithTurnstileAsync(HttpClient client, string userName, string password)
        {
            FormUrlEncodedContent form = new(new Dictionary<string, string>
            {
                ["Input.Username"] = userName,
                ["Input.Password"] = password,
                [TurnstileVerifier.TokenField] = "token-of-the-widget",
                ["__RequestVerificationToken"] = await GetLoginTokenAsync(client)
            });

            return await client.PostAsync(LoginPath, form, Token);
        }

        private sealed class FakeCloudflare(HttpStatusCode status, string answer) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(answer) });
        }

        [Fact]
        public async Task A_label_is_public_and_found_by_its_sku()
        {
            Product product = await AddProductAsync("HTTP-TEST-24");

            HttpResponseMessage response = await NewClient().GetAsync("/l/HTTP-TEST-24", Token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains(product.Name, await response.Content.ReadAsStringAsync(Token));
        }

        [Fact]
        public async Task A_visit_to_the_label_shows_on_the_dashboard_and_the_admin_lands_there()
        {
            Product product = await AddProductAsync("HTTP-VISIT-45");
            HttpRequestMessage visit = new(HttpMethod.Get, "/l/HTTP-VISIT-45");
            visit.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Linux; Android 15) Mobile Safari/537.36");

            Assert.Equal(HttpStatusCode.OK, (await NewClient().SendAsync(visit, Token)).StatusCode);
            HttpClient client = NewClient();
            HttpResponseMessage login = await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);
            Assert.Equal("/Admin/", login.Headers.Location!.OriginalString);
            string dashboard = await client.GetStringAsync("/Admin/", Token);

            Assert.Contains("id=\"dashboard-counts\"", dashboard);
            Assert.Matches($"<a class=\"text-truncate\" href=\"/Admin/Product/Details/{product.Id}\">{Regex.Escape(product.Name)}</a>\\s*<span class=\"fw-semibold\"", dashboard);
            Assert.Contains("aria-labelledby=\"visits-chart-title\"", dashboard);
            Assert.Contains($"href=\"/Admin/Product/Edit/{product.Id}#nutrition\">No energy</a>", dashboard);
            Assert.Contains($"href=\"/Admin/Product/Edit/{product.Id}#operator\">No food business operator</a>", dashboard);
            Assert.Matches("<time datetime=\"\\d{4}-\\d{2}-\\d{2}T\\d{2}:\\d{2}:\\d{2}Z\" data-local-time", dashboard);
            Assert.DoesNotContain(" by integration-test", dashboard);

            using IServiceScope scope = _factory.Services.CreateScope();
            ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.True(await context.LabelVisit.AnyAsync(v => v.ProductId == product.Id && v.Count > 0, Token));
        }

        [Fact]
        public async Task The_theme_and_language_controls_are_named_in_the_label_language()
        {
            await AddProductAsync("HTTP-CONTROLS-41");

            string page = await NewClient().GetStringAsync("/l/HTTP-CONTROLS-41?culture=pt", Token);

            Assert.Contains("aria-label=\"Selecionar tema\"", page);
            Assert.Contains("aria-label=\"Selecionar a língua\"", page);
            Assert.Contains("<span class=\"visually-hidden\">Selecionar tema (<span id=\"themeName\">Sistema</span>)</span>", page);
            Assert.Contains("<span>Claro</span>", page);
            Assert.Contains("<span>Escuro</span>", page);
            Assert.Contains("id=\"themeAuto\" value=\"auto\" autocomplete=\"off\" checked", page);
        }

        [Fact]
        public async Task A_label_without_brand_or_appellation_writes_no_empty_line_and_keeps_the_heading_order()
        {
            await AddProductAsync("HTTP-NO-BRAND-45");

            string page = await NewClient().GetStringAsync("/l/HTTP-NO-BRAND-45", Token);

            Assert.DoesNotContain("<p class=\"fs-1", page);
            Assert.DoesNotContain("<p class=\"fs-3\"></p>", page);
            Assert.DoesNotContain("<h3", page);
            Assert.Matches("<h1[^>]*>[^<]*</h1>(?:(?!<h[3-6]).)*<h2", System.Text.RegularExpressions.Regex.Replace(page, "\\s+", " "));
        }

        [Fact]
        public async Task A_label_with_brand_and_appellation_writes_them_under_the_title()
        {
            await AddProductAsync("HTTP-BRAND-46", wine: new WineInformation { Appellation = "Vinho Verde DOC" }, brand: "Quinta Integração");

            string page = await NewClient().GetStringAsync("/l/HTTP-BRAND-46", Token);

            Assert.Contains("<p class=\"fs-1 fw-medium lh-sm mb-2\">Quinta Integra", page);
            Assert.Contains("<p class=\"fs-3\">Vinho Verde DOC</p>", page);
        }

        [Fact]
        public async Task The_language_form_gets_the_same_page_with_the_chosen_culture()
        {
            await AddProductAsync("HTTP-LANGUAGE-43");

            string page = await NewClient().GetStringAsync("/l/HTTP-LANGUAGE-43?culture=pt", Token);

            Assert.Contains("<form id=\"formLanguage\" class=\"d-flex align-items-center\" action=\"/l/HTTP-LANGUAGE-43\" method=\"get\">", page);
            Assert.Contains("<option value=\"pt\" lang=\"pt\" selected=\"selected\">", page);
            Assert.Contains("<option value=\"el\" lang=\"el\">", page);
            Assert.Contains(">Aplicar</button>", page);
        }

        [Fact]
        public async Task The_theme_script_runs_in_the_head_before_the_page_is_drawn()
        {
            await AddProductAsync("HTTP-THEME-44");

            string page = await NewClient().GetStringAsync("/l/HTTP-THEME-44", Token);

            int head = page.IndexOf("</head>", StringComparison.Ordinal);
            Assert.InRange(page.IndexOf("/js/theme.js", StringComparison.Ordinal), 0, head);
            Assert.True(page.IndexOf("/js/label.js", StringComparison.Ordinal) > head);
            Assert.DoesNotContain("data-bs-theme", page);
        }

        [Theory]
        [InlineData("/l/HTTP-HEADERS-42")]
        [InlineData("/css/label.min.css")]
        public async Task A_public_response_sends_each_security_header_once(string path)
        {
            await AddProductAsync("HTTP-HEADERS-42");

            HttpResponseMessage response = await NewClient().GetAsync(path, Token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(SecurityHeadersExtensions.PublicContentSecurityPolicy, response.Headers.GetValues("Content-Security-Policy").Single());
            Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
            Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
            Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
            Assert.Equal(SecurityHeadersExtensions.PermissionsPolicy, response.Headers.GetValues("Permissions-Policy").Single());
            Assert.Equal("same-origin", response.Headers.GetValues("Cross-Origin-Opener-Policy").Single());
            Assert.Contains("require-trusted-types-for 'script'", response.Headers.GetValues("Content-Security-Policy").Single());
            Assert.False(response.Headers.Contains("Strict-Transport-Security"));
        }

        [Fact]
        public async Task A_versioned_static_file_is_cached_for_a_year_and_an_unversioned_one_for_a_week()
        {
            HttpClient client = NewClient();

            HttpResponseMessage versioned = await client.GetAsync("/css/label.min.css?v=1", Token);
            HttpResponseMessage unversioned = await client.GetAsync("/img/icons.svg", Token);

            Assert.Equal(StaticFileCaching.Versioned, versioned.Headers.GetValues("Cache-Control").Single());
            Assert.Equal(StaticFileCaching.Unversioned, unversioned.Headers.GetValues("Cache-Control").Single());
        }

        [Fact]
        public async Task The_label_loads_the_small_icon_sprite_and_its_signs_by_versioned_urls()
        {
            await AddProductAsync("HTTP-ICONS-42", certifications: new Certifications { Organic = true });

            string page = await NewClient().GetStringAsync("/l/HTTP-ICONS-42", Token);

            Assert.DoesNotContain("bootstrap-icons.svg", page);
            Assert.Matches("""<use id="themeIcon" href="/img/icons\.svg\?v=[^"#]+#circle-half" />""", page);
            Assert.Matches(@"src=""/img/certification-organic\.svg\?v=[^""]+""", page);
            Assert.DoesNotMatch(@"src=""/img/[a-z-]+\.svg""", page);
        }

        [Fact]
        public async Task The_label_page_no_longer_repeats_its_policy_in_a_meta_tag()
        {
            await AddProductAsync("HTTP-HEADERS-42");

            string page = await NewClient().GetStringAsync("/l/HTTP-HEADERS-42", Token);

            Assert.DoesNotContain("http-equiv='Content-Security-Policy'", page);
        }

        [Fact]
        public async Task The_admin_login_gets_the_security_headers_and_a_policy_of_its_own()
        {
            HttpResponseMessage response = await NewClient().GetAsync(LoginPath, Token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(SecurityHeadersExtensions.LoginContentSecurityPolicy(withTurnstile: false), response.Headers.GetValues("Content-Security-Policy").Single());
            Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
            Assert.Equal("same-origin", response.Headers.GetValues("Cross-Origin-Opener-Policy").Single());
        }

        [Fact]
        public async Task A_label_shares_its_own_address()
        {
            await AddProductAsync("HTTP-SHARE-24");

            string page = await NewClient().GetStringAsync("/l/HTTP-SHARE-24", Token);

            Assert.Contains("<meta property=\"og:url\" content=\"http://localhost/l/HTTP-SHARE-24\">", page);
        }

        [Theory]
        [InlineData("it", "stabilizzanti")]
        [InlineData("pt", "estabilizador")]
        [InlineData("en", "stabiliser")]
        [InlineData("de", "Stabilisator")]
        public async Task A_label_names_the_category_as_the_law_does_in_the_visitors_language(string language, string officialName)
        {
            Product product = await AddProductAsync("HTTP-GLOSSARY-24");
            await AddIngredientAsync(product, "Gum arabic", IngredientCategory.Stabiliser);
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-GLOSSARY-24");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token);

            Assert.Contains($"<span class='category'>{officialName}</span>", page);
        }

        [Theory]
        [InlineData("pt", "lípidos", "dos quais saturados")]
        [InlineData("lt", "riebalai", "iš kurių sočiųjų riebalų rūgščių")]
        [InlineData("en", "fat", "of which saturates")]
        public async Task The_nutrition_table_names_nutrients_as_annex_xv_does(string language, string fat, string saturates)
        {
            await AddProductAsync("HTTP-NUTRITION-24", nutrition: new NutritionInformation { FatTotal = 2f, FatSaturates = 1f });
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-NUTRITION-24");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains($"<th scope=\"row\" class=\"border-0 first-letter-upper\">{fat}</th>", page);
            Assert.Contains($"<th scope=\"row\" class=\"fst-italic ps-5\">{saturates}</th>", page);
        }

        [Theory]
        [InlineData("de", "Kasein aus Milch")]
        [InlineData("pt", "caseína de leite")]
        [InlineData("en", "milk casein")]
        public async Task An_allergen_takes_the_name_annex_i_gives_it_over_its_stored_translation(string language, string casein)
        {
            Product product = await AddProductAsync("HTTP-ALLERGEN-24");
            await AddIngredientAsync(product, "Milk casein", IngredientCategory.ClarifyingAgent, allergen: true, new LocalizableStrings { Portuguese = "caseína" });
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-ALLERGEN-24");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains($"<span class='ingredient fw-bold'>{casein}</span>", page);
        }

        [Fact]
        public async Task The_ingredient_form_shows_the_official_names_read_only_and_keeps_the_stored_translation()
        {
            Product product = await AddProductAsync("HTTP-OFFICIAL-24");
            await AddIngredientAsync(product, "Fumaric acid", IngredientCategory.AcidityRegulator, translations: new LocalizableStrings { Portuguese = "Ácido fumárico da casa" });
            Guid id;
            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                id = context.ProductIngredient.Where(pi => pi.ProductId == product.Id).Select(pi => pi.IngredientId).Single();
            }
            HttpClient client = NewClient();
            await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);

            string edit = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync($"/Admin/Ingredient/Edit/{id}", Token));
            string details = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync($"/Admin/Ingredient/Details/{id}", Token));

            Assert.Matches("<dt[^>]*>Translated</dt><dd[^>]*>24 of 24 languages, 24 official</dd>", details);
            Assert.Matches("<dt[^>]*>Portuguese</dt><dd[^>]*>ácido fumárico <span class=\"badge[^\"]*\"[^>]*>Official</span></dd>", details);

            Assert.Matches("<input class=\"form-control\" id=\"official-pt\" value=\"ácido fumárico\" readonly />", edit);
            Assert.Matches("<input [^>]*name=\"LocalizableStrings.Portuguese\" type=\"hidden\" value=\"Ácido fumárico da casa\" />", edit);
        }

        [Theory]
        [InlineData("pt", "ácido L-(+)-tartárico")]
        [InlineData("es", "ácido tartárico")]
        [InlineData("en", "tartaric acid")]
        public async Task An_oenological_substance_takes_the_name_table_2_gives_it(string language, string tartaric)
        {
            Product product = await AddProductAsync("HTTP-SUBSTANCE-24");
            await AddIngredientAsync(product, "Tartaric acid", IngredientCategory.AcidityRegulator, translations: new LocalizableStrings { Portuguese = "Ácido tartárico" });
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-SUBSTANCE-24");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains("<p class='ingredient-list first-letter-upper'>", page);
            Assert.Contains($"<span class='ingredient'>{tartaric}</span>", page);
        }

        [Theory]
        [InlineData("pt", "uvas")]
        [InlineData("de", "Trauben")]
        [InlineData("en", "grapes")]
        public async Task A_raw_material_takes_the_name_article_48a_gives_it(string language, string grapes)
        {
            Product product = await AddProductAsync("HTTP-RAW-24");
            await AddIngredientAsync(product, "Grapes", IngredientCategory.RawMaterial, translations: new LocalizableStrings { Portuguese = "Uvas" });
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-RAW-24");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains($"<span class='ingredient'>{grapes}</span>", page);
        }

        [Theory]
        [InlineData("pt", "Ingredientes, declaração nutricional.")]
        [InlineData("de", "Zutaten, Nährwertdeklaration.")]
        [InlineData("ga", "Comhábhair, dearbhú cothúcháin.")]
        public async Task The_share_description_names_the_sections_as_the_law_does(string language, string description)
        {
            await AddProductAsync("HTTP-SHARE-28");
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-SHARE-28");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Equal(description, System.Text.RegularExpressions.Regex.Match(page, "og:description\" content=\"([^\"]*)\"").Groups[1].Value);
        }

        [Theory]
        [InlineData("pt", "biológico", "Biológico")]
        [InlineData("de", "ökologisch", "Ökologisch")]
        [InlineData("fi", "luonnonmukainen", "Luonnonmukainen")]
        public async Task The_organic_certification_is_named_as_annex_iv_of_2018_848_names_it(string language, string term, string alt)
        {
            await AddProductAsync("HTTP-ORGANIC-30", certifications: new Certifications { Organic = true });
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-ORGANIC-30");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains("interestfor=\"certification-organic\"", page);
            Assert.Contains($"<figcaption id=\"certification-organic\" popover=\"hint\" class=\"figure-caption sign-caption first-letter-upper\" aria-hidden=\"true\">{term}</figcaption>", page);
            Assert.Contains($"alt=\"{alt}\"", page);
        }

        [Theory]
        [InlineData("HTTP-PROVENANCE-31", "PT", "pl", "produkt Portugalii")]
        [InlineData("HTTP-PROVENANCE-33", "PT", "bg", "продукт от Португалия")]
        [InlineData("HTTP-PROVENANCE-35", "ES", "fr", "produit d'Espagne")]
        [InlineData("HTTP-PROVENANCE-36", "PT", "pt", "produto de Portugal")]
        public async Task A_wine_country_is_written_with_the_product_of_term_of_article_45(string sku, string country, string language, string provenance) =>
            await AssertProvenanceAsync(sku, country, language, provenance);

        [Theory]
        [InlineData("HTTP-PROVENANCE-32", "ZA", "de", "Angabe der Herkunft: Südafrika")]
        [InlineData("HTTP-PROVENANCE-34", "XK", "en", "Indication of provenance: XK")]
        [InlineData("HTTP-PROVENANCE-37", "US", "fr", "Indication de la provenance\u00A0: États-Unis")]
        public async Task Another_country_is_named_after_the_title_of_article_45(string sku, string country, string language, string provenance) =>
            await AssertProvenanceAsync(sku, country, language, provenance);

        private async Task AssertProvenanceAsync(string sku, string country, string language, string provenance)
        {
            await AddProductAsync(sku, country: country);
            HttpRequestMessage request = new(HttpMethod.Get, $"/l/{sku}");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains($"<span class=\"d-block first-letter-upper\">{provenance}</span>", page);
        }

        [Fact]
        public async Task The_ean_is_separated_from_its_label_by_a_non_breaking_space()
        {
            await AddProductAsync("HTTP-EAN-27", ean: 5601234567890);

            string page = await (await NewClient().GetAsync("/l/HTTP-EAN-27", Token)).Content.ReadAsStringAsync(Token);

            Assert.Matches(@"<span>EAN</span>&nbsp;\s*<span class=""font-monospace"">5601234567890</span>", page);
        }

        [Theory]
        [InlineData("pt", "sacarose")]
        [InlineData("pl", "sacharoza")]
        [InlineData("en", "sucrose")]
        public async Task An_ingredient_named_sugar_shows_the_name_of_sucrose(string language, string sucrose)
        {
            Product product = await AddProductAsync("HTTP-SUCROSE-24");
            await AddIngredientAsync(product, "Sugar", IngredientCategory.Other);
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-SUCROSE-24");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains($"<span class='ingredient'>{sucrose}</span>", page);
        }

        [Theory]
        [InlineData("pt", FoodBusinessOperatorType.Bottler, "engarrafado por")]
        [InlineData("pt", FoodBusinessOperatorType.ProducerAndBottler, "produzido e engarrafado por")]
        [InlineData("de", FoodBusinessOperatorType.ProducerAndBottler, "hergestellt und abgefüllt von")]
        [InlineData("fi", FoodBusinessOperatorType.ProducerAndBottler, "tuottanut ja pullottanut")]
        [InlineData("el", FoodBusinessOperatorType.ProducerAndBottler, "παράγεται και εμφιαλώνεται από")]
        [InlineData("en", FoodBusinessOperatorType.Importer, "imported by")]
        public async Task The_operator_is_introduced_as_article_46_words_it(string language, FoodBusinessOperatorType type, string indication)
        {
            string sku = $"HTTP-OPERATOR-{(int)type}-24";
            await AddProductAsync(sku, operatorType: type);
            HttpRequestMessage request = new(HttpMethod.Get, $"/l/{sku}");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains($"<h2 class=\"fs-4 first-letter-upper\">{indication}</h2>", page);
        }

        [Theory]
        [InlineData("pt", PackagingOperatorRole.Manufacturer, "Fabricante")]
        [InlineData("ga", PackagingOperatorRole.Manufacturer, "monaróir")]
        [InlineData("en", PackagingOperatorRole.Importer, "importer")]
        public async Task The_packaging_operator_is_headed_by_the_term_the_ppwr_defines_apart_from_the_food_business_operator(string language, PackagingOperatorRole role, string term)
        {
            string sku = $"HTTP-PPWR-{(int)role}-25";
            await AddProductAsync(sku, operatorType: FoodBusinessOperatorType.Bottler, configure: product =>
                product.PackagingOperator = new PackagingOperator { Role = role, Name = "Garrafeira Lda", Address = "Zona Industrial\nLote 2, Leiria", Contact = "info@garrafeira.test" });
            HttpRequestMessage request = new(HttpMethod.Get, $"/l/{sku}");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Matches($"<h2 class=\"fs-4 first-letter-upper\">{term}</h2>\\s*<p>\\s*<span>Garrafeira Lda</span>\\s*<br>\\s*<span>Zona Industrial</span>\\s*<br>\\s*<span>Lote 2, Leiria</span>\\s*<br>\\s*<a href=\"mailto:info@garrafeira.test\"", page);
            Assert.True(page.IndexOf("Quinta de Teste", StringComparison.Ordinal) < page.IndexOf("Garrafeira Lda", StringComparison.Ordinal));
        }

        [Fact]
        public async Task The_same_company_shows_its_contact_once_under_both_indications()
        {
            await AddProductAsync("HTTP-PPWR-SAME-25", operatorType: FoodBusinessOperatorType.ProducerAndBottler, configure: product =>
            {
                product.FoodBusinessOperator.Address = "Rua do Teste 1, Porto";
                product.FoodBusinessOperator.Contact = "+351 220 000 000";
                product.PackagingOperator = new PackagingOperator { Role = PackagingOperatorRole.Manufacturer, SameAsOperator = true, Name = "Ignored" };
            });
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-PPWR-SAME-25");
            request.Headers.AcceptLanguage.ParseAdd("pt");

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Matches("<h2 class=\"fs-4\">\\s*<span class=\"d-block first-letter-upper\">produzido e engarrafado por</span>\\s*<span class=\"d-block first-letter-upper\">Fabricante</span>\\s*</h2>", page);
            Assert.Single(Regex.Matches(page, "<span>Rua do Teste 1, Porto</span>"));
            Assert.Single(Regex.Matches(page, "<a href=\"tel:\\+351220000000\" class=\"link-secondary\">\\+351 220 000 000</a>"));
            Assert.DoesNotContain("Ignored", page);
        }

        [Fact]
        public async Task A_contract_bottled_wine_names_both_companies_the_place_the_code_and_the_note()
        {
            await AddProductAsync("HTTP-BOTTLED-FOR-25", operatorType: FoodBusinessOperatorType.BottledFor, configure: product =>
            {
                product.FoodBusinessOperator.Name = "Quinta Cliente";
                product.FoodBusinessOperator.Address = "Baião, Portugal";
                product.FoodBusinessOperator.BottlerName = "Engarrafadora";
                product.FoodBusinessOperator.BottlerAddress = "Amarante, Portugal";
                product.FoodBusinessOperator.BottlingPlace = "Valença";
                product.FoodBusinessOperator.BottlingCountry = "ES";
                product.FoodBusinessOperator.Code = "PT-12345";
                product.AdditionalInformation = "VAT No. PT 500000000";
            });
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-BOTTLED-FOR-25");
            request.Headers.AcceptLanguage.ParseAdd("pt");

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains("<h2 class=\"fs-4 first-letter-upper\">engarrafado para Quinta Cliente por Engarrafadora</h2>", page);
            Assert.Contains("<span>Engarrafadora</span>", page);
            Assert.Contains("<span>Amarante, Portugal</span>", page);
            Assert.Contains("<span>Local de engarrafamento: Valença, Espanha</span>", page);
            Assert.Contains("<span class=\"font-monospace\">PT-12345</span>", page);
            Assert.Contains("<pre class=\"text-center text-body-secondary\">VAT No. PT 500000000</pre>", page);
        }

        [Fact]
        public async Task Without_a_role_the_label_shows_no_packaging_operator()
        {
            await AddProductAsync("HTTP-PPWR-NONE-25", configure: product =>
                product.PackagingOperator = new PackagingOperator { Name = "Garrafeira sem papel", Address = "Leiria" });

            string page = await NewClient().GetStringAsync("/l/HTTP-PPWR-NONE-25", Token);

            Assert.DoesNotContain("Garrafeira sem papel", page);
        }

        [Theory]
        [InlineData("pt", PackagingGases.BottledInAProtectiveAtmosphere, "Engarrafado em atmosfera protetora")]
        [InlineData("de", PackagingGases.BottledInAProtectiveAtmosphere, "unter Schutzatmosphäre abgefüllt")]
        [InlineData("en", PackagingGases.BottlingMayHappenInAProtectiveAtmosphere, "Bottling may happen in a protective atmosphere")]
        public async Task The_packaging_gases_are_declared_as_article_48a_6_words_it(string language, PackagingGases gases, string particular)
        {
            string sku = $"HTTP-GASES-{(int)gases}-24";
            Product product = await AddProductAsync(sku, gases: gases);
            await AddIngredientAsync(product, $"Integration {sku}", IngredientCategory.Other);
            HttpRequestMessage request = new(HttpMethod.Get, $"/l/{sku}");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains($"<p class=\"first-letter-upper\">{particular}<span>.</span></p>", page);
        }

        [Theory]
        [InlineData("pt", "declaração nutricional", "por 100 ml")]
        [InlineData("de", "Nährwertdeklaration", "je 100 ml")]
        [InlineData("en", "nutrition declaration", "per 100 ml")]
        public async Task The_nutrition_table_is_headed_and_captioned_as_1169_2011_words_it(string language, string heading, string caption)
        {
            await AddProductAsync("HTTP-NUTRITION-25");
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-NUTRITION-25");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains($"<h2 class=\"h3 first-letter-upper\">{heading}</h2>", page);
            Assert.Contains($"<th scope=\"col\" class=\"text-end fw-normal\">{caption}</th>", page);
            Assert.DoesNotContain("(100 ml)", page);
        }

        [Theory]
        [InlineData("pt", "Contém quantidades negligenciáveis de lípidos, saturados, proteínas, sal.")]
        [InlineData("en", "Contains negligible amounts of fat, saturates, protein, salt.")]
        [InlineData("pl", "Zawiera znikome ilości tłuszczu, kwasów tłuszczowych nasyconych, białka, soli.")]
        public async Task Negligible_nutrients_leave_the_table_for_the_statement_of_article_34_5(string language, string statement)
        {
            await AddProductAsync("HTTP-NEGLIGIBLE-29", nutrition: new NutritionInformation { Energy = new Energy(70f), CarbohydrateTotal = 2.6f, CarbohydrateSugar = 0.6f, Protein = 0.1f, Salt = 0.01f });
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-NEGLIGIBLE-29");
            request.Headers.AcceptLanguage.ParseAdd(language);
            HttpClient client = _factory.NewClient(_factory.WithWebHostBuilder(host => host.UseSetting("Producer:NegligibleNutrients", nameof(NegligibleNutrientsFormat.Statement))));

            string page = System.Net.WebUtility.HtmlDecode(await (await client.SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains($"<p class=\"first-letter-upper\">{statement}</p>", page);
            Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(page, "<th scope=\"row\"").Count - 1);
        }

        [Fact]
        public async Task Negligible_nutrients_keep_their_rows_unless_the_producer_chooses_the_statement()
        {
            await AddProductAsync("HTTP-NEGLIGIBLE-30", nutrition: new NutritionInformation { Energy = new Energy(70f), CarbohydrateTotal = 2.6f, CarbohydrateSugar = 0.6f, Protein = 0.1f, Salt = 0.01f });

            string page = System.Net.WebUtility.HtmlDecode(await NewClient().GetStringAsync("/l/HTTP-NEGLIGIBLE-30", Token));

            Assert.Equal(7, System.Text.RegularExpressions.Regex.Matches(page, "<th scope=\"row\"").Count);
            Assert.DoesNotContain("Contains negligible amounts of", page);
        }

        [Fact]
        public async Task A_portion_other_than_100_ml_is_declared_in_addition_to_100_ml()
        {
            await AddProductAsync("HTTP-PORTION-26", nutrition: new NutritionInformation { PortionVolume = 150f, Energy = new Energy(120f, 501f), CarbohydrateSugar = 3f });
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-PORTION-26");
            request.Headers.AcceptLanguage.ParseAdd("pt");

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains("<th scope=\"col\" class=\"text-end fw-normal\">por 100 ml</th>", page);
            Assert.Contains("<th scope=\"col\" class=\"text-end fw-normal\">por porção (150 ml)</th>", page);
            Assert.Matches(@"data-value='80'>80</span>\s*<span class='unit'>kcal</span>[\s\S]*data-value='120'>120</span>\s*<span class='unit'>kcal</span>", page);
        }

        [Theory]
        [InlineData("pt", "ingredientes")]
        [InlineData("de", "Zutaten")]
        [InlineData("cs", "složení")]
        public async Task The_list_of_ingredients_is_headed_as_article_18_words_it(string language, string heading)
        {
            Product product = await AddProductAsync("HTTP-HEADING-24");
            await AddIngredientAsync(product, "Integration HTTP-HEADING-24", IngredientCategory.Other);
            HttpRequestMessage request = new(HttpMethod.Get, "/l/HTTP-HEADING-24");
            request.Headers.AcceptLanguage.ParseAdd(language);

            string page = System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));

            Assert.Contains($"<h2 class=\"h3 first-letter-upper\">{heading}</h2>", page);
        }

        [Theory]
        [InlineData("de", WineCategory.SparklingWine, "mild")]
        [InlineData("de", WineCategory.Wine, "süß")]
        [InlineData("pt", WineCategory.AeratedSparklingWine, "doce")]
        [InlineData("en", WineCategory.Wine, "sweet")]
        public async Task The_label_names_the_sugar_content_as_annex_iii_does_for_its_wine(string language, WineCategory category, string sweet)
        {
            string sku = $"HTTP-SUGAR-{(int)category}-24";
            await AddProductAsync(sku, new WineInformation { Category = category, SugarContent = WineSugarContent.Sweet });

            string page = await LabelPageAsync(sku, language);

            Assert.Matches($@"<div class=""p-2 first-letter-upper"">\s*{Regex.Escape(sweet)}\s*</div>", page);
        }

        [Theory]
        [InlineData("de", WineCategory.LiqueurWine, "Likörwein")]
        [InlineData("pt", WineCategory.SparklingWine, "Vinho espumante natural")]
        [InlineData("pt", WineCategory.SemiSparklingWine, "Vinho frisante natural")]
        [InlineData("en", WineCategory.WineOfOverripeGrapes, "Wine of overripe grapes")]
        public async Task The_label_names_a_wine_category_as_annex_vii_does(string language, WineCategory category, string name)
        {
            string sku = $"HTTP-CATEGORY-{(int)category}-24";
            await AddProductAsync(sku, new WineInformation { Category = category });

            string page = await LabelPageAsync(sku, language);

            Assert.Matches($@"<div class=""p-2"">\s*{Regex.Escape(name)}\s*</div>", page);
        }

        [Theory]
        [InlineData("pt", "Vinho", "desalcoolizado", "Branco")]
        [InlineData("en", "Wine", "de-alcoholised", "White")]
        [InlineData("de", "Wein", "entalkoholisierter", "Weiß")]
        public async Task A_de_alcoholised_wine_shows_its_term_and_colour_each_on_its_own(string language, string category, string term, string colour)
        {
            const string sku = "HTTP-DEALC-24";
            await AddProductAsync(sku, new WineInformation { Category = WineCategory.Wine, Colour = WineColour.White, Dealcoholisation = Dealcoholisation.Dealcoholised, Alcohol = 0f });

            string page = await LabelPageAsync(sku, language);

            Assert.Matches($@"<div class=""p-2"">\s*{Regex.Escape(category)}\s*</div>\s*<div class=""p-2 first-letter-upper"">\s*{Regex.Escape(term)}\s*</div>\s*<div class=""p-2"">\s*{Regex.Escape(colour)}\s*</div>", page);
        }

        [Fact]
        public async Task The_migration_turns_each_old_type_into_a_category_and_a_colour()
        {
            using IServiceScope scope = _factory.Services.CreateScope();
            string connectionString = scope.ServiceProvider.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection")!.Replace("Database=elabel", "Database=elabel_wine_type");
            DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options;
            await using ApplicationDbContext context = new(options, new HttpContextAccessor());
            IMigrator migrator = context.GetService<IMigrator>();
            await context.Database.EnsureDeletedAsync(Token);
            await migrator.MigrateAsync("20261220164624_RestrictIngredientDelete", Token);

            for (int type = 1; type <= 6; type++)
                await InsertOldProductAsync(context, type);
            await InsertOldProductAsync(context, null);
            await migrator.MigrateAsync(cancellationToken: Token);

            List<(int? Type, int? Category, int? Colour)> rows = [.. (await context.Database
                .SqlQueryRaw<MigratedWine>("SELECT Name, WineCategory AS Category, WineColour AS Colour FROM Product")
                .ToListAsync(Token))
                .Select(row => (row.Name == "none" ? (int?)null : int.Parse(row.Name), row.Category, row.Colour))
                .OrderBy(row => row.Item1)];

            Assert.Equal<(int?, int?, int?)>([(null, null, null), (1, 1, 1), (2, 1, 2), (3, 1, 3), (4, 4, null), (5, 3, null), (6, 1, 4)], rows);
            await context.Database.EnsureDeletedAsync(Token);
        }

        [Fact]
        public async Task The_migration_clears_the_translations_of_standard_ingredients_and_turns_the_unknown_ones_custom()
        {
            using IServiceScope scope = _factory.Services.CreateScope();
            string connectionString = scope.ServiceProvider.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection")!.Replace("Database=elabel", "Database=elabel_standard_names");
            DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options;
            await using ApplicationDbContext context = new(options, new HttpContextAccessor());
            IMigrator migrator = context.GetService<IMigrator>();
            await context.Database.EnsureDeletedAsync(Token);
            await migrator.MigrateAsync("20261222114257_AddLabelVisits", Token);

            const string translated = "{\"pt\":\"x\"}";
            foreach ((string name, bool custom) in new[] { (" Sulphites ", false), ("Organic grapes", false), ("Old vine grapes", true) })
                await context.Database.ExecuteSqlAsync($"INSERT INTO [Ingredient] ([Id], [Name], [Category], [Allergen], [Custom], [LocalizableStrings]) VALUES ({Guid.NewGuid()}, {name}, 12, 0, {custom}, {translated})", Token);
            await migrator.MigrateAsync(cancellationToken: Token);

            List<MigratedIngredient> rows = await context.Database
                .SqlQueryRaw<MigratedIngredient>("SELECT LTRIM(RTRIM([Name])) AS Name, [Custom], [LocalizableStrings] AS Translations FROM [Ingredient] ORDER BY [Name]")
                .ToListAsync(Token);

            Assert.Equal([new("Old vine grapes", true, translated), new("Organic grapes", true, translated), new("Sulphites", false, "{}")], rows);
            await context.Database.EnsureDeletedAsync(Token);
        }

        private sealed record MigratedIngredient(string Name, bool Custom, string Translations);

        // Fills every column the old table requires with a neutral value, so the test does not repeat its schema.
        private async Task InsertOldProductAsync(ApplicationDbContext context, int? type)
        {
            List<RequiredColumn> columns = await context.Database.SqlQueryRaw<RequiredColumn>(
                "SELECT COLUMN_NAME AS Name, DATA_TYPE AS Type FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Product' AND IS_NULLABLE = 'NO' AND COLUMN_DEFAULT IS NULL")
                .ToListAsync(Token);
            Dictionary<string, object> values = columns.Where(column => column.Name != "Name").ToDictionary(column => column.Name, column => column.Type switch
            {
                "uniqueidentifier" => (object)Guid.NewGuid(),
                "datetime2" or "datetime" => DateTime.UtcNow,
                "nvarchar" or "varchar" => "x",
                "bit" => false,
                "real" or "float" => 0f,
                _ => 0,
            });
            values["Name"] = type?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "none";
            if (type is not null)
                values["WineType"] = type;

            string names = string.Join(", ", values.Keys.Select(name => $"[{name}]"));
            string parameters = string.Join(", ", values.Keys.Select((_, index) => $"{{{index}}}"));
            // The names come from the schema and every value is a parameter.
            string insert = $"INSERT INTO Product ({names}) VALUES ({parameters})";
            await context.Database.ExecuteSqlRawAsync(insert, values.Values, Token);
        }

        private sealed record RequiredColumn(string Name, string Type);

        private sealed record MigratedWine(string Name, int? Category, int? Colour);

        private async Task<string> LabelPageAsync(string sku, string language)
        {
            HttpRequestMessage request = new(HttpMethod.Get, $"/l/{sku}");
            request.Headers.AcceptLanguage.ParseAdd(language);

            return System.Net.WebUtility.HtmlDecode(await (await NewClient().SendAsync(request, Token)).Content.ReadAsStringAsync(Token));
        }

        [Theory]
        [InlineData(LoginPath)]
        [InlineData("/l/HTTP-HEADERS-24")]
        [InlineData("/page-that-does-not-exist")]
        public async Task Responses_leave_https_and_the_server_name_to_the_proxy(string path)
        {
            await AddProductAsync("HTTP-HEADERS-24");

            HttpResponseMessage response = await NewClient().GetAsync(path, Token);

            Assert.False(response.Headers.Contains("Strict-Transport-Security"));
            Assert.False(response.Headers.Contains("Server"));
            if (response.Headers.TryGetValues("X-Frame-Options", out IEnumerable<string>? frameOptions))
                Assert.Single(frameOptions);
        }

        [Fact]
        public async Task The_error_page_speaks_to_visitors()
        {
            HttpResponseMessage response = await NewClient().GetAsync("/Home/Error/500", Token);

            string page = await response.Content.ReadAsStringAsync(Token);
            Assert.DoesNotContain("ASPNETCORE_ENVIRONMENT", page);
            Assert.Contains("site administrator", page);
        }

        [Theory]
        [InlineData("/Admin")]
        [InlineData("/admin/product")]
        [InlineData("/%41dmin/Product")]
        [InlineData("/Admin/Product/Preview/00000000-0000-0000-0000-000000000001")]
        [InlineData(LoginPath)]
        [InlineData("/identity/account/logout")]
        [InlineData("/Home/Info")]
        [InlineData("/home/info/1")]
        public async Task With_an_admin_port_the_admin_is_a_404_on_the_public_one(string path)
        {
            HttpResponseMessage response = await NewClient(AppWithAdminPort(), PublicPort).GetAsync(path, Token);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.DoesNotContain("href=\"/Admin\"", await response.Content.ReadAsStringAsync(Token));
        }

        [Fact]
        public async Task With_an_admin_port_a_login_posted_to_the_public_one_is_a_404()
        {
            FormUrlEncodedContent form = new(new Dictionary<string, string> { ["Input.Username"] = DatabaseInitializer.AdminName, ["Input.Password"] = ELabelFactory.AdminPassword });

            HttpResponseMessage response = await NewClient(AppWithAdminPort(), PublicPort).PostAsync(LoginPath, form, Token);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Theory]
        [InlineData("/")]
        [InlineData("/Home/Privacy")]
        [InlineData("/healthz")]
        [InlineData("/css/label.min.css")]
        [InlineData("/l/HTTP-ADMINPORT-1")]
        public async Task With_an_admin_port_the_public_pages_answer_on_both(string path)
        {
            await AddProductAsync("HTTP-ADMINPORT-1");
            WebApplicationFactory<Program> app = AppWithAdminPort();

            Assert.Equal(HttpStatusCode.OK, (await NewClient(app, PublicPort).GetAsync(path, Token)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await NewClient(app, AdminPort).GetAsync(path, Token)).StatusCode);
        }

        [Fact]
        public async Task With_an_admin_port_the_admin_works_there_and_its_qr_code_opens_the_public_address()
        {
            Product product = await AddProductAsync("HTTP-ADMINPORT-2");
            HttpClient client = NewClient(AppWithAdminPort(), AdminPort);
            HttpResponseMessage login = await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);

            string details = await client.GetStringAsync($"/Admin/Product/Details/{product.Id}", Token);

            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
            Assert.Contains("https://labels.example/l/HTTP-ADMINPORT-2", details);
            Assert.DoesNotContain("http://localhost/l/", details);
            Assert.Contains("href=\"/Admin\"", await client.GetStringAsync("/", Token));
        }

        [Fact]
        public async Task Without_an_admin_port_the_qr_code_keeps_the_address_in_use()
        {
            Product product = await AddProductAsync("HTTP-ADMINPORT-3");
            HttpClient client = NewClient();
            await PostLoginAsync(client, DatabaseInitializer.AdminName, ELabelFactory.AdminPassword);

            string details = await client.GetStringAsync($"/Admin/Product/Details/{product.Id}", Token);

            Assert.Contains("http://localhost/l/HTTP-ADMINPORT-3", details);
            Assert.Contains("href=\"/Admin\"", await client.GetStringAsync("/", Token));
        }

        private const int PublicPort = 8080;
        private const int AdminPort = 8081;

        private WebApplicationFactory<Program> AppWithAdminPort() => _factory.WithWebHostBuilder(host => host
            .UseSetting("ADMIN_PORT", AdminPort.ToString())
            .UseSetting("PUBLIC_URL", "https://labels.example"));

        private HttpClient NewClient(WebApplicationFactory<Program> app, int port)
        {
            HttpClient client = _factory.NewClient(app);
            client.DefaultRequestHeaders.Add(ELabelFactory.LocalPortHeader, port.ToString());
            return client;
        }

        private HttpClient NewClient() => _factory.NewClient();

        private static async Task<HttpResponseMessage> PostLoginAsync(HttpClient client, string userName, string password, string? returnUrl = null)
        {
            return await PostLoginAsync(client, await GetLoginTokenAsync(client), userName, password, returnUrl);
        }

        private static async Task<HttpResponseMessage> PostLoginAsync(HttpClient client, string token, string userName, string password, string? returnUrl)
        {
            string path = returnUrl == null ? LoginPath : $"{LoginPath}?ReturnUrl={Uri.EscapeDataString(returnUrl)}";
            FormUrlEncodedContent form = new(new Dictionary<string, string>
            {
                ["Input.Username"] = userName,
                ["Input.Password"] = password,
                ["__RequestVerificationToken"] = token
            });

            return await client.PostAsync(path, form, Token);
        }

        private static async Task<string> GetLoginTokenAsync(HttpClient client)
        {
            string page = await client.GetStringAsync(LoginPath, Token);

            return AntiforgeryToken().Match(page).Groups[1].Value;
        }

        private async Task AddIngredientAsync(Product product, string name, IngredientCategory category, bool allergen = false, LocalizableStrings? translations = null)
        {
            using IServiceScope scope = _factory.Services.CreateScope();
            ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            if (context.ProductIngredient.Any(pi => pi.ProductId == product.Id))
                return;

            Ingredient ingredient = new() { Id = Guid.NewGuid(), Name = name, Category = category, Allergen = allergen, Custom = true, LocalizableStrings = translations ?? new() };
            context.Ingredient.Add(ingredient);
            context.ProductIngredient.Add(new ProductIngredient { Id = Guid.NewGuid(), ProductId = product.Id, IngredientId = ingredient.Id });
            await context.SaveChangesAsync(Token);
        }

        private async Task<Product> AddProductAsync(string sku, WineInformation? wine = null, FoodBusinessOperatorType operatorType = FoodBusinessOperatorType.None, PackagingGases gases = PackagingGases.None, NutritionInformation? nutrition = null, ulong? ean = null, Certifications? certifications = null, string? country = null, string? brand = null, Action<Product>? configure = null)
        {
            using IServiceScope scope = _factory.Services.CreateScope();
            ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Product? existing = context.Product.FirstOrDefault(p => p.Logistics.Sku == sku);
            if (existing != null)
                return existing;

            Product product = new()
            {
                Id = Guid.NewGuid(),
                Name = $"Integration Reserva {sku}",
                Brand = brand,
                Kind = ProductKind.Wine,
                Volume = 0.75f,
                WineInformation = wine ?? new WineInformation(),
                PackagingGases = gases,
                NutritionInformation = nutrition ?? new NutritionInformation(),
                ResponsibleConsumption = new ResponsibleConsumption(),
                Certifications = certifications ?? new Certifications(),
                FoodBusinessOperator = new FoodBusinessOperator { Type = operatorType, Name = "Quinta de Teste" },
                PackagingOperator = new PackagingOperator(),
                Logistics = new Logistics { Sku = sku, Ean = ean, Country = country },
                Portability = new Portability(),
                CreatedOn = DateTime.UtcNow,
                CreatedBy = "integration-test",
                UpdatedOn = DateTime.UtcNow,
                UpdatedBy = "integration-test"
            };
            configure?.Invoke(product);
            context.Add(product);
            await context.SaveChangesAsync(Token);

            return product;
        }

        [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
        private static partial Regex AntiforgeryToken();
    }
}
