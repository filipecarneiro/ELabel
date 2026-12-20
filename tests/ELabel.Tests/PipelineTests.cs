namespace ELabel.Tests
{
    public class PipelineTests
    {
        [Theory]
        [InlineData("UseHsts(")]
        [InlineData("UseHttpsRedirection(")]
        public void The_app_leaves_https_to_the_reverse_proxy(string call)
        {
            Assert.DoesNotContain(call, File.ReadAllText(Path.Combine(RepositoryRoot(), "Program.cs")));
        }

        [Fact]
        public void The_app_does_not_name_its_web_server()
        {
            Assert.Contains("AddServerHeader = false", File.ReadAllText(Path.Combine(RepositoryRoot(), "Program.cs")));
        }

        [Fact]
        public void The_database_is_migrated_once_at_startup()
        {
            string root = RepositoryRoot();

            Assert.DoesNotContain("Migrate()", File.ReadAllText(Path.Combine(root, "Program.cs")));
            Assert.Single(File.ReadAllText(Path.Combine(root, "Middleware", "DatabaseInitializationStartupFilter.cs")).Split("Database.Migrate()").Skip(1));
        }

        internal static string RepositoryRoot()
        {
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ELabel.csproj")))
                directory = directory.Parent;

            return directory?.FullName ?? throw new DirectoryNotFoundException("ELabel.csproj was not found above the test output.");
        }
    }
}
