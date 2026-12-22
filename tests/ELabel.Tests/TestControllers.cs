using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace ELabel.Tests
{
    /// <summary>
    /// Gives a controller built outside MVC the TempData that a request would give it.
    /// </summary>
    internal static class TestControllers
    {
        public static T WithTempData<T>(this T controller) where T : Controller
        {
            controller.TempData = new TempDataDictionary(new DefaultHttpContext(), new MemoryTempDataProvider());
            return controller;
        }

        private sealed class MemoryTempDataProvider : ITempDataProvider
        {
            private IDictionary<string, object> _values = new Dictionary<string, object>();

            public IDictionary<string, object> LoadTempData(HttpContext context) => _values;

            public void SaveTempData(HttpContext context, IDictionary<string, object> values) => _values = values;
        }
    }
}
