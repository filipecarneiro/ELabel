using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using System.Text.Encodings.Web;

namespace ELabel.TagHelpers
{
    public enum SectionLayout
    {
        /// <summary>A grid of form-field columns.</summary>
        Form,

        /// <summary>A description list of display-field pairs.</summary>
        List,

        Plain,
    }

    /// <summary>
    /// A card of the admin, with a heading the page's section navigation lists.
    /// </summary>
    [HtmlTargetElement("admin-section")]
    public sealed class AdminSectionTagHelper : TagHelper
    {
        [HtmlAttributeName("title")]
        public string Title { get; set; } = "";

        [HtmlAttributeName("description")]
        public string? Description { get; set; }

        /// <summary>Takes the description from this property's metadata.</summary>
        [HtmlAttributeName("description-for")]
        public ModelExpression? DescriptionFor { get; set; }

        [HtmlAttributeName("layout")]
        public SectionLayout Layout { get; set; } = SectionLayout.Form;

        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; } = null!;

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            string? id = output.Attributes["id"]?.Value?.ToString();
            string? description = Description ?? DescriptionFor?.Metadata.Description;
            if (id is not null)
                SectionNavTagHelper.Register(ViewContext.HttpContext, id, Title);

            output.TagName = "section";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.AddClass("card", HtmlEncoder.Default);
            output.AddClass("mb-4", HtmlEncoder.Default);
            output.AddClass("admin-section", HtmlEncoder.Default);

            TagBuilder heading = new("h2");
            heading.AddCssClass("h5 mb-0");
            heading.InnerHtml.Append(Title);
            if (id is not null)
            {
                heading.Attributes["id"] = id + "-title";
                output.Attributes.SetAttribute("aria-labelledby", id + "-title");
            }

            TagBuilder header = new("div");
            header.AddCssClass("card-header bg-body-tertiary py-3");
            header.InnerHtml.AppendHtml(heading);
            if (!string.IsNullOrWhiteSpace(description))
            {
                TagBuilder text = new("p");
                text.AddCssClass("small text-body-secondary mb-0 mt-1");
                text.InnerHtml.AppendHtml(LegalCitations.Link(description));
                header.InnerHtml.AppendHtml(text);
            }

            output.PreContent.AppendHtml(header);
            output.PreContent.AppendHtml("<div class=\"card-body\">");
            output.PreContent.AppendHtml(Layout switch
            {
                SectionLayout.Form => "<div class=\"row g-3\">",
                SectionLayout.List => "<dl class=\"row mb-0 admin-details\">",
                _ => "",
            });
            output.PostContent.AppendHtml(Layout switch
            {
                SectionLayout.Form => "</div>",
                SectionLayout.List => "</dl>",
                _ => "",
            });
            output.PostContent.AppendHtml("</div>");
        }
    }

    /// <summary>
    /// The page's navigation to its sections, one link for each admin-section with an id.
    /// </summary>
    [HtmlTargetElement("section-nav", TagStructure = TagStructure.WithoutEndTag)]
    public sealed class SectionNavTagHelper : TagHelper
    {
        private static readonly object SectionsKey = new();

        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; } = null!;

        internal static void Register(HttpContext httpContext, string id, string title)
        {
            if (httpContext.Items[SectionsKey] is not List<(string Id, string Title)> sections)
                httpContext.Items[SectionsKey] = sections = [];
            sections.Add((id, title));
        }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "nav";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.SetAttribute("id", "section-nav");
            output.Attributes.SetAttribute("aria-label", "Sections");
            output.AddClass("nav", HtmlEncoder.Default);
            output.AddClass("nav-pills", HtmlEncoder.Default);
            output.AddClass("flex-nowrap", HtmlEncoder.Default);
            output.AddClass("flex-lg-column", HtmlEncoder.Default);
            output.AddClass("overflow-x-auto", HtmlEncoder.Default);
            output.AddClass("small", HtmlEncoder.Default);
            // The sections come after the navigation in the page, so the links are written when the page is, once all have registered.
            output.Content.SetHtmlContent(new Links(ViewContext.HttpContext));
        }

        private sealed class Links(HttpContext httpContext) : IHtmlContent
        {
            public void WriteTo(TextWriter writer, HtmlEncoder encoder)
            {
                foreach ((string id, string title) in httpContext.Items[SectionsKey] as List<(string Id, string Title)> ?? [])
                {
                    TagBuilder link = new("a");
                    link.AddCssClass("nav-link text-nowrap");
                    link.Attributes["href"] = "#" + id;
                    link.InnerHtml.Append(title);
                    link.WriteTo(writer, encoder);
                }
            }
        }
    }

    /// <summary>
    /// A term and its value in a description list: the child content, or the model's value as the admin shows it.
    /// </summary>
    [HtmlTargetElement("display-field")]
    public sealed class DisplayFieldTagHelper : TagHelper
    {
        [HtmlAttributeName("asp-for")]
        public ModelExpression? For { get; set; }

        [HtmlAttributeName("property")]
        public string? Property { get; set; }

        [HtmlAttributeName("label")]
        public string? Label { get; set; }

        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; } = null!;

        public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
        {
            ModelExpression? expression = For ?? (Property is string name
                ? new ModelExpression(name, ViewContext.ViewData.ModelExplorer.GetExplorerForProperty(name)
                    ?? throw new InvalidOperationException($"The model has no property {name}."))
                : null);
            TagHelperContent child = await output.GetChildContentAsync();

            output.TagName = null;
            output.TagMode = TagMode.StartTagAndEndTag;

            TagBuilder term = new("dt");
            term.AddCssClass("col-sm-4 col-xl-3 fw-normal text-body-secondary");
            term.InnerHtml.Append(Label ?? expression?.Metadata.GetDisplayName() ?? "");

            TagBuilder value = new("dd");
            value.AddCssClass("col-sm-8 col-xl-9");
            value.InnerHtml.AppendHtml(child.IsEmptyOrWhiteSpace && expression is not null ? Value(expression) : child);

            output.Content.AppendHtml(term);
            output.Content.AppendHtml(value);
        }

        private IHtmlContent Value(ModelExpression expression)
        {
            object? model = expression.Model;
            if (model is null || (model is string text && string.IsNullOrWhiteSpace(text)))
                return new HtmlString("<span class=\"text-body-secondary\">Not set</span>");

            if (model is bool flag)
                return new HtmlString(flag
                    ? "<i class=\"bi bi-check-circle-fill text-success\" aria-hidden=\"true\"></i> Yes"
                    : "<i class=\"bi bi-dash-circle text-body-secondary\" aria-hidden=\"true\"></i> No");

            if (expression.Metadata.IsEnum)
            {
                string number = Convert.ToInt64(model, System.Globalization.CultureInfo.InvariantCulture).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string? name = (expression.Metadata.EnumGroupedDisplayNamesAndValues ?? []).FirstOrDefault(pair => pair.Value == number).Key.Name;
                return new StringHtmlContent(name ?? model.ToString() ?? "");
            }

            // Not Html.Display(name): it reads ViewData first, so a property called Title showed the page title.
            string? format = expression.Metadata.DisplayFormatString;
            return new StringHtmlContent(format is null
                ? expression.ModelExplorer.GetSimpleDisplayText()
                : string.Format(System.Globalization.CultureInfo.CurrentCulture, format, model));
        }
    }

    /// <summary>The page title with its actions, which wrap under it on a narrow screen.</summary>
    [HtmlTargetElement("page-header")]
    public sealed class PageHeaderTagHelper : TagHelper
    {
        [HtmlAttributeName("title")]
        public string Title { get; set; } = "";

        [HtmlAttributeName("subtitle")]
        public string? Subtitle { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "div";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.SetAttribute("class", "d-flex flex-wrap align-items-center gap-2 mb-4");

            TagBuilder heading = new("h1");
            heading.AddCssClass("h3 mb-0");
            heading.InnerHtml.Append(Title);

            TagBuilder titles = new("div");
            titles.AddCssClass("me-auto");
            titles.InnerHtml.AppendHtml(heading);
            if (!string.IsNullOrWhiteSpace(Subtitle))
            {
                TagBuilder subtitle = new("p");
                subtitle.AddCssClass("text-body-secondary mb-0");
                subtitle.InnerHtml.Append(Subtitle);
                titles.InnerHtml.AppendHtml(subtitle);
            }

            output.PreContent.AppendHtml(titles);
            output.PreContent.AppendHtml("<div class=\"d-flex flex-wrap gap-2\">");
            output.PostContent.AppendHtml("</div>");
        }
    }

    /// <summary>
    /// The search box of a list, with its filter chips beside it on a wide screen and in an offcanvas panel on a narrow one.
    /// </summary>
    [HtmlTargetElement("list-search")]
    public sealed class ListSearchTagHelper(IUrlHelperFactory urlHelperFactory) : TagHelper
    {
        [HtmlAttributeName("placeholder")]
        public string Placeholder { get; set; } = "";

        [HtmlAttributeName("value")]
        public string? Value { get; set; }

        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; } = null!;

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            string action = urlHelperFactory.GetUrlHelper(ViewContext).Action("Index")!;
            string search = System.Net.WebUtility.HtmlEncode(Value ?? "");
            string placeholder = System.Net.WebUtility.HtmlEncode(Placeholder);

            output.TagName = "div";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.SetAttribute("class", "mb-3");
            output.PreContent.AppendHtml($"""
                <form method="get" action="{action}" role="search" class="d-flex gap-2 mb-2">
                    <div class="input-group">
                        <span class="input-group-text"><i class="bi bi-search" aria-hidden="true"></i></span>
                        <input name="filterText" class="form-control" type="search" aria-label="Search" placeholder="{placeholder}" value="{search}" />
                        <button type="submit" class="btn btn-outline-secondary">Search</button>
                    </div>
                    <button type="button" class="btn btn-outline-secondary d-lg-none" data-bs-toggle="offcanvas" data-bs-target="#list-filters" aria-controls="list-filters">
                        <i class="bi bi-funnel" aria-hidden="true"></i><span class="visually-hidden">Filters</span>
                    </button>
                </form>
                <div class="offcanvas-lg offcanvas-end" tabindex="-1" id="list-filters" aria-labelledby="list-filters-title">
                    <div class="offcanvas-header">
                        <h2 class="offcanvas-title h5" id="list-filters-title">Filters</h2>
                        <button type="button" class="btn-close" data-bs-dismiss="offcanvas" data-bs-target="#list-filters" aria-label="Close"></button>
                    </div>
                    <div class="offcanvas-body d-flex flex-wrap gap-2 align-content-start">
                """);
            output.PostContent.AppendHtml("</div></div>");
        }
    }

    /// <summary>A chip that filters the list by its value; the chip of the current filter is pressed.</summary>
    [HtmlTargetElement("filter-chip", TagStructure = TagStructure.WithoutEndTag)]
    public sealed class FilterChipTagHelper(IUrlHelperFactory urlHelperFactory) : TagHelper
    {
        [HtmlAttributeName("value")]
        public string Value { get; set; } = "";

        [HtmlAttributeName("text")]
        public string? Text { get; set; }

        [HtmlAttributeName("current")]
        public string? Current { get; set; }

        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; } = null!;

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            bool active = string.Equals(Value, Current ?? "", StringComparison.OrdinalIgnoreCase);

            output.TagName = "a";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.SetAttribute("href", urlHelperFactory.GetUrlHelper(ViewContext).Action("Index", new { filterText = Value }));
            output.Attributes.SetAttribute("class", active ? "btn btn-sm rounded-pill btn-secondary" : "btn btn-sm rounded-pill btn-outline-secondary");
            if (active)
                output.Attributes.SetAttribute("aria-current", "true");
            output.Content.Append(Text ?? Value);
        }
    }
}
