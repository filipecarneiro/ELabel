using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace ELabel.Extensions
{
    /// <summary>
    /// What an admin action did, kept in TempData across its redirect and shown once by the layout.
    /// </summary>
    public static class StatusMessage
    {
        public const string Key = "StatusMessage";

        public static void SetStatus(this ITempDataDictionary tempData, string message) => tempData[Key] = message;
    }
}
