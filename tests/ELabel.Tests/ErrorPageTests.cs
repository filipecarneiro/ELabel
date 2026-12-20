namespace ELabel.Tests
{
    public class ErrorPageTests
    {
        [Theory]
        [InlineData("Views/Shared/Error.cshtml")]
        [InlineData("Areas/Admin/Views/Shared/Error.cshtml")]
        public void The_error_page_speaks_to_visitors_not_to_developers(string view)
        {
            string page = File.ReadAllText(Path.Combine(PipelineTests.RepositoryRoot(), view));

            Assert.DoesNotContain("ASPNETCORE_ENVIRONMENT", page);
            Assert.Contains("site administrator", page);
        }
    }
}
