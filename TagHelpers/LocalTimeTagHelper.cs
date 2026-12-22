using Microsoft.AspNetCore.Razor.TagHelpers;
using System.Globalization;

namespace ELabel.TagHelpers
{
    /// <summary>
    /// A moment stored in UTC, written in UTC for a page without JavaScript; admin.js rewrites it in the visitor's time zone.
    /// </summary>
    [HtmlTargetElement("local-time", TagStructure = TagStructure.WithoutEndTag)]
    public sealed class LocalTimeTagHelper : TagHelper
    {
        public DateTime Value { get; set; }

        /// <summary>Written as the time since, such as "2 hours ago", with the moment itself in the tooltip.</summary>
        public bool Relative { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            // SQL Server returns datetime2 with an unspecified kind, though the app only ever writes UTC.
            DateTime utc = Value.Kind == DateTimeKind.Local ? Value.ToUniversalTime() : DateTime.SpecifyKind(Value, DateTimeKind.Utc);

            output.TagName = "time";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.SetAttribute("datetime", utc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));
            output.Attributes.SetAttribute("data-local-time", null);
            if (Relative)
                output.Attributes.SetAttribute("data-relative", null);
            output.Content.SetContent(utc.ToString("d MMM yyyy, HH:mm 'UTC'", CultureInfo.InvariantCulture));
        }
    }
}
