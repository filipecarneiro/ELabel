namespace ELabel.Tests
{
    public class RepositoryAutomationTests
    {
        [Theory]
        [InlineData("nuget")]
        [InlineData("docker")]
        [InlineData("docker-compose")]
        [InlineData("github-actions")]
        public void Dependabot_watches_every_kind_of_dependency(string ecosystem)
        {
            string config = File.ReadAllText(Path.Combine(PipelineTests.RepositoryRoot(), ".github", "dependabot.yml"));

            Assert.Contains($"package-ecosystem: {ecosystem}\n", config.ReplaceLineEndings("\n"));
        }

        [Fact]
        public void The_image_is_smoke_tested_and_scanned_before_it_is_pushed()
        {
            string workflow = File.ReadAllText(Path.Combine(PipelineTests.RepositoryRoot(), ".github", "workflows", "docker-image.yml"));

            int smokeTest = workflow.IndexOf("tests/ELabel.ImageTests", StringComparison.Ordinal);
            int scan = workflow.IndexOf("aquasecurity/trivy-action", StringComparison.Ordinal);
            int push = workflow.IndexOf("push: true", StringComparison.Ordinal);

            Assert.True(smokeTest > 0 && scan > smokeTest && push > scan, "The workflow must smoke test, then scan, then push.");
        }
    }
}
