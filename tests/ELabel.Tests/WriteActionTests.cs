using ELabel.Areas.Admin.Controllers;
using Microsoft.AspNetCore.Mvc;
using System.Reflection;

namespace ELabel.Tests
{
    public class WriteActionTests
    {
        [Theory]
        [InlineData(nameof(ProductController.Duplicate))]
        [InlineData(nameof(ProductController.DeleteImage))]
        public void Actions_that_change_data_only_accept_a_validated_post(string action)
        {
            MethodInfo method = typeof(ProductController).GetMethod(action)!;

            Assert.NotNull(method.GetCustomAttribute<HttpPostAttribute>());
            Assert.Null(method.GetCustomAttribute<HttpGetAttribute>());
            Assert.NotNull(method.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
        }
    }
}
