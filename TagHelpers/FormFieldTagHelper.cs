using ELabel.Localization;
using ELabel.Validation;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using System.ComponentModel.DataAnnotations;

namespace ELabel.TagHelpers
{
    public enum FieldHelp
    {
        Auto,
        Inline,
        Popover,
        None,
    }

    /// <summary>
    /// A labelled admin field: the control its metadata calls for (or the child content), its unit, its help and its validation message.
    /// </summary>
    [HtmlTargetElement("form-field")]
    public sealed class FormFieldTagHelper(IHtmlGenerator generator, IUrlHelperFactory urlHelperFactory) : TagHelper
    {
        // Help longer than this moves behind an info button, so the form stays short.
        internal const int InlineHelpLength = 60;

        [HtmlAttributeName("asp-for")]
        public ModelExpression? For { get; set; }

        /// <summary>A property of the current model by name, for templates that loop over the metadata.</summary>
        [HtmlAttributeName("property")]
        public string? Property { get; set; }

        [HtmlAttributeName("unit")]
        public string? Unit { get; set; }

        /// <summary>A decorative image beside a switch, such as a certification logo.</summary>
        [HtmlAttributeName("image")]
        public string? Image { get; set; }

        [HtmlAttributeName("help")]
        public FieldHelp Help { get; set; } = FieldHelp.Auto;

        /// <summary>A link button after the control, such as a translation shortcut.</summary>
        [HtmlAttributeName("addon-href")]
        public string? AddonHref { get; set; }

        [HtmlAttributeName("addon-icon")]
        public string? AddonIcon { get; set; }

        [HtmlAttributeName("addon-title")]
        public string? AddonTitle { get; set; }

        /// <summary>Attributes for the generated control, such as <c>input-autocomplete</c>.</summary>
        [HtmlAttributeName(DictionaryAttributePrefix = "input-")]
        public IDictionary<string, string?> InputAttributes { get; set; } = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; } = null!;

        internal ModelExpression Expression => For ?? (Property is string name
            ? new ModelExpression(name, ViewContext.ViewData.ModelExplorer.GetExplorerForProperty(name)
                ?? throw new InvalidOperationException($"The model has no property {name}."))
            : throw new InvalidOperationException("A form-field needs asp-for or property."));

        internal string HelpId => TagBuilder.CreateSanitizedId(ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(Expression.Name), generator.IdAttributeDotReplacement) + "-help";

        internal string? Description => Help == FieldHelp.None ? null : Expression.Metadata.Description;

        /// <summary>Whether the field is required, always or by a condition its model meets now; null when it never is.</summary>
        internal bool? Required
        {
            get
            {
                IReadOnlyList<object> validators = Expression.Metadata.ValidatorMetadata;
                if (validators.Any(validator => validator is RequiredAttribute or CompulsoryAttribute))
                    return true;

                return validators.OfType<RequiredIfAttribute>().FirstOrDefault() is RequiredIfAttribute condition
                    ? condition.AppliesTo(Expression.ModelExplorer.Container?.Model)
                    : null;
            }
        }

        public override void Init(TagHelperContext context) => context.Items[typeof(FormFieldTagHelper)] = this;

        public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
        {
            ModelExpression expression = Expression;
            TagHelperContent child = await output.GetChildContentAsync();

            output.TagName = "div";
            output.TagMode = TagMode.StartTagAndEndTag;
            if (!output.Attributes.ContainsName("class"))
                output.Attributes.SetAttribute("class", "col-12");

            bool isSwitch = child.IsEmptyOrWhiteSpace && expression.Metadata.UnderlyingOrModelType == typeof(bool);
            output.Content.SetHtmlContent(isSwitch ? Switch(expression) : Field(expression, child));
        }

        private HtmlContentBuilder Field(ModelExpression expression, TagHelperContent child)
        {
            bool popover = Description is string text && (Help == FieldHelp.Popover || (Help == FieldHelp.Auto && text.Length > InlineHelpLength));

            TagBuilder header = new("div");
            header.AddCssClass("d-flex align-items-center gap-1 mb-1");
            TagBuilder label = generator.GenerateLabel(ViewContext, expression.ModelExplorer, expression.Name, labelText: null, htmlAttributes: new { @class = "form-label mb-0" });
            AppendIfAny(label.InnerHtml, RequiredMark());
            header.InnerHtml.AppendHtml(label);
            if (popover)
                header.InnerHtml.AppendHtml(PopoverButton(expression));

            IHtmlContent control = child.IsEmptyOrWhiteSpace ? Control(expression) : child;
            HtmlContentBuilder field = new();
            field.AppendHtml(header);
            field.AppendHtml(Unit is null && AddonHref is null ? control : InputGroup(control));
            AppendIfAny(field, HelpText(popover));
            AppendIfAny(field, Validation(expression));
            return field;
        }

        private HtmlContentBuilder Switch(ModelExpression expression)
        {
            Dictionary<string, object?> attributes = ControlAttributes("form-check-input");
            attributes["role"] = "switch";

            TagBuilder check = new("div");
            check.AddCssClass("form-check form-switch mb-0 flex-grow-1");
            check.InnerHtml.AppendHtml(generator.GenerateCheckBox(ViewContext, expression.ModelExplorer, expression.Name, isChecked: null, htmlAttributes: attributes));
            check.InnerHtml.AppendHtml(generator.GenerateHiddenForCheckbox(ViewContext, expression.ModelExplorer, expression.Name));
            check.InnerHtml.AppendHtml(generator.GenerateLabel(ViewContext, expression.ModelExplorer, expression.Name, labelText: null, htmlAttributes: new { @class = "form-check-label" }));
            AppendIfAny(check.InnerHtml, HelpText(popover: false));
            AppendIfAny(check.InnerHtml, Validation(expression));

            HtmlContentBuilder content = new();
            if (Image is null)
            {
                content.AppendHtml(check);
                return content;
            }

            TagBuilder row = new("div");
            row.AddCssClass("d-flex align-items-start gap-3");
            row.InnerHtml.AppendHtml(check);
            TagBuilder image = new("img") { TagRenderMode = TagRenderMode.SelfClosing };
            image.AddCssClass("field-image");
            image.Attributes["src"] = urlHelperFactory.GetUrlHelper(ViewContext).Content(Image);
            image.Attributes["alt"] = "";
            image.Attributes["loading"] = "lazy";
            row.InnerHtml.AppendHtml(image);
            content.AppendHtml(row);
            return content;
        }

        private IHtmlContent Control(ModelExpression expression)
        {
            ModelExplorer explorer = expression.ModelExplorer;
            Type type = expression.Metadata.UnderlyingOrModelType;

            if (expression.Metadata.ValidatorMetadata.OfType<CountryCodeAttribute>().FirstOrDefault() is CountryCodeAttribute country)
                return generator.GenerateSelect(ViewContext, explorer, "(none)", expression.Name, CountryItems(country, explorer.Model as string), allowMultiple: false, htmlAttributes: ControlAttributes("form-select"));

            if (expression.Metadata.IsEnum)
            {
                IEnumerable<SelectListItem> items = (expression.Metadata.EnumGroupedDisplayNamesAndValues ?? []).Select(pair => new SelectListItem(pair.Key.Name, pair.Value));
                string? optionLabel = expression.Metadata.IsNullableValueType ? "(none)" : null;
                return generator.GenerateSelect(ViewContext, explorer, optionLabel, expression.Name, items, allowMultiple: false, htmlAttributes: ControlAttributes("form-select"));
            }

            if (expression.Metadata.DataTypeName == nameof(DataType.MultilineText))
                return generator.GenerateTextArea(ViewContext, explorer, expression.Name, rows: 3, columns: 0, htmlAttributes: ControlAttributes("form-control"));

            Dictionary<string, object?> attributes = ControlAttributes("form-control");
            // GeneratePassword never writes the posted value back, unlike a text box with a password type.
            if (expression.Metadata.DataTypeName == nameof(DataType.Password))
                return generator.GeneratePassword(ViewContext, explorer, expression.Name, value: null, htmlAttributes: attributes);

            attributes.TryAdd("type", InputType(type, expression.Metadata.DataTypeName));
            if (type == typeof(float) || type == typeof(double) || type == typeof(decimal))
                attributes.TryAdd("inputmode", "decimal");

            // A file input never echoes a value.
            object? value = type == typeof(IFormFile) ? null : explorer.Model;
            return generator.GenerateTextBox(ViewContext, explorer, expression.Name, value, format: null, htmlAttributes: attributes);
        }

        /// <summary>
        /// The countries by English name with their code, the Member States first; a stored code the list lacks stays as an option,
        /// so saving reports it instead of clearing it.
        /// </summary>
        internal static IEnumerable<SelectListItem> CountryItems(CountryCodeAttribute country, string? current)
        {
            SelectListGroup memberStates = new() { Name = "Member States" };
            SelectListGroup others = new() { Name = "Other countries" };
            IEnumerable<SelectListItem> countries = CountryCodeAttribute.Names.Names
                .Where(pair => !country.MemberStateOnly || MemberStates.Codes.Contains(pair.Key))
                .Select(pair => (Code: pair.Key, Name: pair.Value.GetValueOrDefault("en") ?? pair.Key))
                .OrderBy(pair => !MemberStates.Codes.Contains(pair.Code))
                .ThenBy(pair => pair.Name, StringComparer.Create(System.Globalization.CultureInfo.InvariantCulture, ignoreCase: true))
                .Select(pair => new SelectListItem($"{pair.Name} ({pair.Code})", pair.Code)
                {
                    Group = country.MemberStateOnly ? null : MemberStates.Codes.Contains(pair.Code) ? memberStates : others,
                });

            return !string.IsNullOrEmpty(current) && !country.IsValid(current)
                ? countries.Prepend(new SelectListItem($"{current} (not in the list)", current))
                : countries;
        }

        // Not ulong: it holds codes such as the EAN, whose digits a number input would round and let the wheel change.
        private static readonly HashSet<Type> CountTypes = [typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long)];

        internal static string InputType(Type type, string? dataTypeName) =>
            type == typeof(IFormFile) ? "file"
            : CountTypes.Contains(type) ? "number"
            : dataTypeName == nameof(DataType.Url) ? "url"
            : "text";

        private Dictionary<string, object?> ControlAttributes(string cssClass)
        {
            Dictionary<string, object?> attributes = new(StringComparer.OrdinalIgnoreCase) { ["class"] = cssClass };
            if (Description is not null)
                attributes["aria-describedby"] = HelpId;
            if (Required == true)
                attributes["aria-required"] = "true";
            foreach ((string name, string? value) in InputAttributes)
                attributes[name] = value;
            return attributes;
        }

        private TagBuilder InputGroup(IHtmlContent control)
        {
            TagBuilder group = new("div");
            group.AddCssClass("input-group");
            group.InnerHtml.AppendHtml(control);
            if (Unit is not null)
            {
                TagBuilder unit = new("span");
                unit.AddCssClass("input-group-text");
                unit.InnerHtml.Append(Unit);
                group.InnerHtml.AppendHtml(unit);
            }
            if (AddonHref is not null)
            {
                TagBuilder addon = new("a");
                addon.AddCssClass("btn btn-outline-secondary");
                addon.Attributes["href"] = AddonHref;
                addon.Attributes["target"] = "_blank";
                addon.Attributes["rel"] = "noopener";
                addon.Attributes["title"] = AddonTitle;
                addon.Attributes["aria-label"] = AddonTitle;
                addon.InnerHtml.AppendHtml($"<i class=\"bi {AddonIcon ?? "bi-box-arrow-up-right"}\" aria-hidden=\"true\"></i>");
                group.InnerHtml.AppendHtml(addon);
            }
            return group;
        }

        private TagBuilder PopoverButton(ModelExpression expression)
        {
            // admin.js opens it on click and closes it on a click outside, so the links inside it can be followed.
            TagBuilder button = new("a");
            button.AddCssClass("link-secondary lh-1 field-help");
            button.Attributes["role"] = "button";
            button.Attributes["tabindex"] = "0";
            button.Attributes["data-bs-toggle"] = "popover";
            button.Attributes["data-bs-trigger"] = "click";
            button.Attributes["data-bs-html"] = "true";
            button.Attributes["data-bs-content"] = LegalCitations.LinkToString(Description!);
            button.Attributes["aria-label"] = $"About {expression.Metadata.GetDisplayName()}";
            button.InnerHtml.AppendHtml("<i class=\"bi bi-info-circle\" aria-hidden=\"true\"></i>");
            return button;
        }

        private TagBuilder? HelpText(bool popover)
        {
            if (Description is null)
                return null;

            TagBuilder help = new(popover ? "span" : "div");
            help.AddCssClass(popover ? "visually-hidden" : "form-text mt-1");
            help.Attributes["id"] = HelpId;
            help.InnerHtml.AppendHtml(LegalCitations.Link(Description));
            return help;
        }

        // required-fields.js shows or hides a conditional mark as its condition changes.
        private TagBuilder? RequiredMark()
        {
            if (Required is not bool required)
                return null;

            TagBuilder mark = new("span");
            mark.AddCssClass(required ? "required-mark text-danger ms-1" : "required-mark text-danger ms-1 d-none");
            mark.Attributes["aria-hidden"] = "true";
            mark.InnerHtml.Append("*");
            return mark;
        }

        private TagBuilder? Validation(ModelExpression expression) =>
            generator.GenerateValidationMessage(ViewContext, expression.ModelExplorer, expression.Name, message: null, tag: "div", htmlAttributes: new { @class = "text-danger small mt-1" });

        private static void AppendIfAny(IHtmlContentBuilder builder, IHtmlContent? content)
        {
            if (content is not null)
                builder.AppendHtml(content);
        }
    }

    /// <summary>Points a control written inside a form-field at the field's help, and marks it required as the field is.</summary>
    [HtmlTargetElement("input", Attributes = "asp-for")]
    [HtmlTargetElement("select", Attributes = "asp-for")]
    [HtmlTargetElement("textarea", Attributes = "asp-for")]
    public sealed class FormFieldControlTagHelper : TagHelper
    {
        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            if (!context.Items.TryGetValue(typeof(FormFieldTagHelper), out object? item) || item is not FormFieldTagHelper field)
                return;

            if (field.Description is not null && !output.Attributes.ContainsName("aria-describedby"))
                output.Attributes.SetAttribute("aria-describedby", field.HelpId);
            if (field.Required == true && !output.Attributes.ContainsName("aria-required"))
                output.Attributes.SetAttribute("aria-required", "true");
        }
    }
}
