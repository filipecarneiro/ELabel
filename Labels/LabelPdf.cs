using ELabel.Extensions;
using ELabel.Localization;
using ELabel.Models;
using ELabel.Resources;
using ELabel.ViewModels;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using Image = ELabel.Models.Image;

namespace ELabel.Labels
{
    /// <summary>
    /// The public label page as an A4 PDF/A-2U, laid out and worded as the page prints, for the operator to file with a certification body.
    /// </summary>
    public sealed class LabelPdf(
        IGlossary glossary,
        ICountryNames countryNames,
        IProvenancePhrases provenance,
        IStringLocalizer<SharedResource> localizer,
        IOptions<Producer> producer,
        IWebHostEnvironment environment,
        ILogger<LabelPdf> logger)
    {
        // Sizes follow the page's Bootstrap rules on a 190 mm print width: 1 CSS px is 0.75 pt.
        private const float Px = 0.75f;
        private const float Body = 16 * Px;
        private const float TitleSize = 32.8f * Px;
        private const float HeadingSize = 25.1f * Px;
        private const float OperatorHeadingSize = 22.6f * Px;
        private const float Gap = 16 * Px;
        private const string Text = "#212529";
        private const string Secondary = "#595C5F";
        private const string Rule = "#C8C9CA";
        private const string TableRule = "#DEE2E6";

        public const string Software = "Open E-Label";

        /// <summary>The download name: the software, then the product (its SKU, else its id), then the culture, in lower case with hyphens for spaces.</summary>
        public static string FileName(LabelDto label, CultureInfo culture)
        {
            string name = $"{Software}-{label.Logistics?.Sku ?? label.Id.ToString()}-{culture.Name}";
            return string.Join('-', name.ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) + ".pdf";
        }

        /// <summary>Renders the label in that culture; the admin, where it is called, runs in the invariant culture.</summary>
        public byte[] Render(LabelRead read, CultureInfo culture)
        {
            CultureInfo previous = CultureInfo.CurrentCulture, previousUi = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = culture;
            try
            {
                return Render(read);
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
                CultureInfo.CurrentUICulture = previousUi;
            }
        }

        private string Subject(CultureInfo culture, string language) =>
            $"{TextCase.UpperFirst(glossary.GetOfficial("ingredients", language), culture)} · {TextCase.UpperFirst(glossary.GetOfficial("nutrition declaration", language), culture)}";

        internal static string Keywords(LabelDto label) =>
            string.Join(", ", new[] { label.Brand, label.WineInformation?.Appellation, label.Logistics?.Sku, label.Logistics?.Ean?.ToString(CultureInfo.InvariantCulture) }
                .Where(keyword => !string.IsNullOrWhiteSpace(keyword)));

        private byte[] Render(LabelRead read)
        {
            LabelPdfSetup.EnsureInitialized();

            CultureInfo culture = CultureInfo.CurrentCulture;
            string language = culture.TwoLetterISOLanguageName;
            LabelDto label = read.Label;

            byte[] pdf = Document.Create(document => document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(10, Unit.Millimetre);
                    page.DefaultTextStyle(style => style.FontFamily(LabelPdfSetup.Sans).FontSize(Body).FontColor(Text).LineHeight(1.5f));
                    page.Content().PaddingHorizontal(12 * Px).Column(column => Compose(column, label, read.Images, culture, language));
                }))
                .WithMetadata(new DocumentMetadata
                {
                    Title = label.Title ?? label.Name,
                    Author = string.IsNullOrWhiteSpace(producer.Value.Name) ? label.FoodBusinessOperator?.Name : producer.Value.Name,
                    Subject = Subject(culture, language),
                    Keywords = Keywords(label),
                    Language = culture.Name,
                    Creator = Software,
                    Producer = Software,
                })
                .WithSettings(new DocumentSettings { PDFA_Conformance = PDFA_Conformance.PDFA_2U })
                .GeneratePdf();

            logger.LogInformation("Rendered the PDF label of {ProductId} in {Language}: {Bytes} bytes", label.Id, language, pdf.Length);

            return pdf;
        }

        private void Compose(ColumnDescriptor column, LabelDto label, IReadOnlyList<Image> images, CultureInfo culture, string language)
        {
            column.Item().PaddingVertical(Gap).Column(header =>
            {
                header.Item().AlignCenter().Text((label.Title ?? label.Name).ToUpper(culture)).FontSize(TitleSize).LineHeight(1.2f);
                if (!string.IsNullOrWhiteSpace(label.Brand))
                    header.Item().AlignCenter().Text(label.Brand).FontSize(TitleSize).LineHeight(1.2f);
                if (!string.IsNullOrWhiteSpace(label.WineInformation?.Appellation))
                    header.Item().PaddingTop(Gap / 2).AlignCenter().Text(label.WineInformation.Appellation).FontSize(HeadingSize);
            });

            if (StandardImage(images) is Image standard)
                column.Item().PaddingBottom(Gap).AlignCenter().Width(standard.Width * Px).Height(standard.Height * Px).Image(PrintImage(images, standard).Content).FitArea();

            ComposeWine(column, label, culture, language);
            // A section moves whole to the next page rather than split under its heading.
            column.Item().PreventPageBreak().Column(section => ComposeIngredients(section, label, culture, language));
            column.Item().PreventPageBreak().Column(section => ComposeNutrition(section, label, culture, language));
            column.Item().PreventPageBreak().Column(section => ComposeSigns(section, localizer["Responsible Consumption"], ResponsibleConsumptionSigns(label.ResponsibleConsumption), rule: true));
            column.Item().PreventPageBreak().Column(section => ComposeSigns(section, localizer["Certifications"], CertificationSigns(label.Certifications), rule: false));
            ComposeOperators(column, label, language);
            ComposeAdditionalInformation(column, label);
            ComposeLogistics(column, label, language);
            ComposeFooter(column);
        }

        private static Image? StandardImage(IReadOnlyList<Image> images) =>
            images.FirstOrDefault(i => i.PixelDensity == Image.StandardPixelDensity) ?? images.FirstOrDefault();

        // The page's size at 96 ppi, so a print needs about three times the pixels for 300 ppi.
        private const int PrintPixelsPerInch = 300;

        /// <summary>The smallest stored size that prints the standard image at 300 ppi, else the largest.</summary>
        internal static Image PrintImage(IReadOnlyList<Image> images, Image standard) =>
            images.Where(i => i.Width * 96 >= standard.Width * PrintPixelsPerInch).MinBy(i => i.Width)
            ?? images.MaxBy(i => i.Width)!;

        private void ComposeWine(ColumnDescriptor column, LabelDto label, CultureInfo culture, string language)
        {
            if (label.WineInformation is null && label.Volume is null)
                return;

            List<string> items = WineItems(label, culture, language);
            column.Item().AlignCenter().Row(row =>
            {
                foreach (string item in items)
                    row.AutoItem().Padding(8 * Px).Text(item);
            });
            HorizontalRule(column);
        }

        /// <summary>The items under the title, in the order the public page shows them; the localizer reads the current UI culture.</summary>
        internal List<string> WineItems(LabelDto label, CultureInfo culture, string language)
        {
            WineInformation? wine = label.WineInformation;
            List<string> items = [];
            if (wine?.Category is WineCategory category)
                items.Add(glossary.GetOfficial(WineCategoryTerms.GlossaryTerm(category), language));
            if (wine is not null && WineCategoryTerms.GlossaryTerm(wine.Dealcoholisation) is string dealcoholisation)
                items.Add(TextCase.UpperFirst(glossary.GetOfficial(dealcoholisation, language), culture));
            if (wine?.Colour is WineColour colour)
                items.Add(localizer[WineCategoryTerms.ResourceKey(colour)]);
            if (wine?.SugarContent is WineSugarContent sugar)
                items.Add(TextCase.UpperFirst(glossary.GetOfficial(SugarContentTerms.GlossaryTerm(sugar, wine.Category), language), culture));
            if (label.Volume is float volume)
                items.Add(string.Format(culture, "{0:G} l", volume));
            if (wine?.Alcohol is float alcohol)
                items.Add(string.Format(culture, "{0:G} % vol.", alcohol));

            return items;
        }

        private void ComposeIngredients(ColumnDescriptor column, LabelDto label, CultureInfo culture, string language)
        {
            if (label.ProductIngredients is not { Count: > 0 })
                return;

            Heading(column, TextCase.UpperFirst(glossary.GetOfficial("ingredients", language), culture));

            IngredientListForCategoryFormat format = producer.Value.IngredientListFormat;
            (string start, string separator, string end) = IngredientListText.Delimiters(format, language);
            IReadOnlyList<IngredientListGroup> groups = IngredientListText.Compose(label.ProductIngredients, format, glossary, name => localizer[name], language);

            column.Item().PaddingLeft(8 * Px).PaddingBottom(Gap).Text(text =>
            {
                bool first = true;
                string Upper(string value)
                {
                    string result = first ? TextCase.UpperFirst(value, culture) : value;
                    first = false;
                    return result;
                }

                for (int g = 0; g < groups.Count; g++)
                {
                    IngredientListGroup group = groups[g];
                    if (group.Category is not null)
                        text.Span(Upper(group.Category) + start);

                    for (int i = 0; i < group.Ingredients.Count; i++)
                    {
                        TextSpanDescriptor span = text.Span(Upper(group.Ingredients[i].Text));
                        if (group.Ingredients[i].Allergen)
                            span.Bold();
                        if (i < group.Ingredients.Count - 1)
                            text.Span(separator);
                    }

                    if (group.Category is not null)
                        text.Span(end);
                    text.Span(g < groups.Count - 1 ? ", " : ".");
                }
            });

            if (label.PackagingGases is PackagingGases gases && gases != PackagingGases.None && PackagingGasTerms.GlossaryTerm(gases) is string gas)
                column.Item().PaddingLeft(8 * Px).PaddingBottom(Gap).Text(TextCase.UpperFirst(glossary.GetOfficial(gas, language), culture) + ".");

            HorizontalRule(column);
        }

        private void ComposeNutrition(ColumnDescriptor column, LabelDto label, CultureInfo culture, string language)
        {
            NutritionInformation? nutrition = label.NutritionInformation;
            if (nutrition?.Energy is null)
                return;

            string Nutrient(string term) => glossary.GetOfficial(term, language);

            Heading(column, TextCase.UpperFirst(Nutrient("nutrition declaration"), culture));

            // Article 32(2) requires the declaration per 100 ml; Article 33 allows a portion only in addition, quantified.
            bool hasPortion = nutrition.PortionVolume != 100f;
            NutritionInformation[] columns = hasPortion ? [nutrition.ScaledTo(100f), nutrition] : [nutrition];
            IReadOnlyList<string> negligible = NegligibleNutrients.GlossaryTerms(columns[0], producer.Value.NegligibleNutrients);

            // As on the page, a total followed by its 'of which' row has no rule under its name.
            List<(string Name, bool Indented, bool Ruled, Func<NutritionInformation, string> Value)> rows = [];
            void Add(string term, bool indented, bool ruled, Func<NutritionInformation, float> value, float tolerance, short decimals)
            {
                if (!negligible.Contains(term))
                    rows.Add((indented ? Nutrient($"of which {term}") : TextCase.UpperFirst(Nutrient(term), culture), indented, ruled,
                        n => NutritionValues.Nutrient(value(n), tolerance, decimals, culture).Text + " g"));
            }

            Add("fat", false, negligible.Contains("saturates"), n => n.FatTotal, NegligibleNutrients.Fat, 1);
            Add("saturates", true, true, n => n.FatSaturates, NegligibleNutrients.Saturates, 1);
            Add("carbohydrate", false, negligible.Contains("sugars"), n => n.CarbohydrateTotal, NegligibleNutrients.Carbohydrate, 1);
            Add("sugars", true, true, n => n.CarbohydrateSugar, NegligibleNutrients.Sugars, 1);
            Add("protein", false, true, n => n.Protein, NegligibleNutrients.Protein, 1);
            Add("salt", false, true, n => n.Salt, NegligibleNutrients.Salt, 2);

            column.Item().PaddingBottom(Gap).Table(table =>
            {
                table.ColumnsDefinition(definition =>
                {
                    definition.RelativeColumn();
                    foreach (NutritionInformation _ in columns)
                        definition.RelativeColumn();
                });

                // The energy name heads its kJ and kcal rows, drawn as two cells: a spanning cell leaves a gap below the table rows.
                uint values = (uint)columns.Length;
                table.Cell().Row(1).Column(1).Element(Cell);
                table.Cell().Row(1).Column(2).Element(Cell).AlignRight().Text(Nutrient("per 100 ml"));
                if (hasPortion)
                    table.Cell().Row(1).Column(3).Element(Cell).AlignRight().Text($"{Nutrient("per portion")} ({string.Format(culture, "{0:G} ml", nutrition.PortionVolume)})");

                table.Cell().Row(2).Column(1).Element(c => Cell(c, ruled: false)).Text(TextCase.UpperFirst(Nutrient("energy"), culture)).Bold();
                table.Cell().Row(3).Column(1).Element(Cell);
                for (uint c = 0; c < values; c++)
                {
                    table.Cell().Row(2).Column(c + 2).Element(Cell).AlignRight().Text(NutritionValues.Energy(columns[c].Energy.KilojouleValue, culture) + "\u00A0kJ");
                    table.Cell().Row(3).Column(c + 2).Element(Cell).AlignRight().Text(NutritionValues.Energy(columns[c].Energy.Kilocalorie, culture) + "\u00A0kcal");
                }

                uint r = 4;
                foreach ((string name, bool indented, bool ruled, Func<NutritionInformation, string> value) in rows)
                {
                    IContainer head = table.Cell().Row(r).Column(1).Element(c => Cell(c, ruled));
                    if (indented)
                        head.PaddingLeft(40 * Px).Text(name).Bold().Italic();
                    else
                        head.Text(name).Bold();
                    for (uint c = 0; c < values; c++)
                        table.Cell().Row(r).Column(c + 2).Element(Cell).AlignRight().Text(value(columns[c]));
                    r++;
                }
            });

            if (negligible.Count > 0)
                column.Item().PaddingBottom(Gap).Text(TextCase.UpperFirst(NegligibleStatement.Compose(glossary, negligible, language), culture));

            HorizontalRule(column);
        }

        private static IContainer Cell(IContainer cell) => Cell(cell, ruled: true);

        private static IContainer Cell(IContainer cell, bool ruled) =>
            (ruled ? cell.BorderBottom(1 * Px).BorderColor(TableRule) : cell).Padding(8 * Px);

        private static List<(string File, float Width)> ResponsibleConsumptionSigns(ResponsibleConsumption? consumption)
        {
            List<(string, float)> signs = [];
            if (consumption is null)
                return signs;
            if (consumption.WarningDrinkingDuringPregnancy)
                signs.Add(("warning-drinking-during-pregnancy.svg", 50));
            if (consumption.WarningDrinkingBelowLegalAge)
                signs.Add(("warning-drinking-below-legal-age.svg", 50));
            if (consumption.WarningDrinkingWhenDriving)
                signs.Add(("warning-drinking-when-driving.svg", 50));
            return signs;
        }

        private static List<(string File, float Width)> CertificationSigns(Certifications? certifications)
        {
            List<(string, float)> signs = [];
            if (certifications is null)
                return signs;
            if (certifications.Organic)
                signs.Add(("certification-organic.svg", 74.63f));
            if (certifications.Vegetarian)
                signs.Add(("certification-v-label-vegetarian.svg", 42.49f));
            if (certifications.Vegan)
                signs.Add(("certification-v-label-vegan.svg", 37.67f));
            return signs;
        }

        // The page shows each sign's name only as a hover tooltip, so a printed page carries the signs alone.
        private void ComposeSigns(ColumnDescriptor column, string heading, List<(string File, float Width)> signs, bool rule)
        {
            if (signs.Count == 0)
                return;

            Heading(column, heading);
            column.Item().PaddingHorizontal(48 * Px).PaddingBottom(Gap).Row(row =>
            {
                foreach ((string file, float width) in signs)
                    row.RelativeItem().AlignCenter().Padding(16 * Px).Width(width * Px).Height(50 * Px).Svg(ReadSvg(file));
            });

            if (rule)
                HorizontalRule(column);
        }

        private string ReadSvg(string file)
        {
            using Stream stream = environment.WebRootFileProvider.GetFileInfo($"img/{file}").CreateReadStream();
            using StreamReader reader = new(stream);
            return reader.ReadToEnd();
        }

        private void ComposeOperators(ColumnDescriptor column, LabelDto label, string language)
        {
            foreach (LabelContact contact in LabelOperators.Blocks(label, glossary, key => localizer[key], countryNames, language))
                column.Item().PaddingBottom(Gap).DefaultTextStyle(style => style.FontColor(Secondary)).Column(block => ComposeContact(block, contact));
        }

        private static void ComposeContact(ColumnDescriptor block, LabelContact contact)
        {
            for (int index = 0; index < contact.Headings.Count; index++)
                block.Item().PaddingBottom(index == contact.Headings.Count - 1 ? 8 * Px : 0).AlignCenter().Text(TextCase.UpperFirst(contact.Headings[index], CultureInfo.CurrentCulture)).FontSize(OperatorHeadingSize);
            foreach (string line in contact.IdentityLines)
                block.Item().AlignCenter().Text(line);
            if (!string.IsNullOrWhiteSpace(contact.Contact))
            {
                string text = contact.Contact.Trim();
                if (ContactLink.Href(text) is string href)
                    block.Item().AlignCenter().Hyperlink(href).Text(text);
                else
                    block.Item().AlignCenter().Text(text);
            }
            if (!string.IsNullOrWhiteSpace(contact.Code))
                block.Item().AlignCenter().Text(contact.Code).FontFamily(LabelPdfSetup.Mono);
            if (!string.IsNullOrWhiteSpace(contact.Place))
                block.Item().AlignCenter().Text(contact.Place);
            if (contact.Bottler is LabelContact bottler)
                foreach ((string line, int index) in bottler.IdentityLines.Select((line, index) => (line, index)))
                    block.Item().PaddingTop(index == 0 ? 8 * Px : 0).AlignCenter().Text(line);
        }

        private static void ComposeAdditionalInformation(ColumnDescriptor column, LabelDto label)
        {
            List<string> lines = LabelContact.Lines(label.AdditionalInformation).ToList();
            for (int index = 0; index < lines.Count; index++)
                column.Item().PaddingBottom(index == lines.Count - 1 ? Gap : 0).AlignCenter()
                      .Text(lines[index]).FontColor(Secondary).FontFamily(LabelPdfSetup.Mono).FontSize(14 * Px);
        }

        private void ComposeLogistics(ColumnDescriptor column, LabelDto label, string language)
        {
            Logistics? logistics = label.Logistics;
            if (logistics?.Ean is null && logistics?.Country is null)
                return;

            column.Item().PaddingBottom(Gap).DefaultTextStyle(style => style.FontColor(Secondary)).Column(block =>
            {
                if (logistics.Ean is ulong ean)
                    block.Item().AlignCenter().Text(text =>
                    {
                        text.Span("EAN ");
                        text.Span(ean.ToString(CultureInfo.InvariantCulture)).FontFamily(LabelPdfSetup.Mono);
                    });
                if (logistics.Country is string country)
                    block.Item().AlignCenter().Text(TextCase.UpperFirst(ProvenancePhrases.Line(provenance, glossary, countryNames, country, language), CultureInfo.CurrentCulture));
            });
        }

        private void ComposeFooter(ColumnDescriptor column)
        {
            column.Item().PaddingTop(Gap).BorderTop(1 * Px).BorderColor(TableRule).Background("#F8F9FA").Padding(Gap)
                  .DefaultTextStyle(style => style.FontColor(Secondary).FontSize(14 * Px)).AlignCenter().Text(text =>
                  {
                      text.Span($"{localizer["Electronic label provided by"]} ");
                      text.Hyperlink(Software, "https://github.com/filipecarneiro/ELabel#readme");
                      text.Span(".  ");
                      text.Hyperlink(localizer["Web Accessibility Guidelines"], "https://www.w3.org/TR/WCAG22/");
                      text.Span(".");
                  });
        }

        private static void Heading(ColumnDescriptor column, string text) =>
            column.Item().PaddingBottom(8 * Px).Text(text).FontSize(HeadingSize).LineHeight(1.2f);

        private static void HorizontalRule(ColumnDescriptor column) =>
            column.Item().PaddingBottom(Gap).LineHorizontal(1 * Px).LineColor(Rule);
    }
}
