using ELabel.Localization;
using ELabel.Models;
using ELabel.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ELabel.Data
{
    /// <summary>
    /// The admin's overview: counts, the labels that still lack something, recent changes and visits.
    /// </summary>
    public sealed class DashboardReader(ApplicationDbContext context, IGlossary glossary, IOptions<Producer> producer)
    {
        public const int RecentDays = 30;
        public const int ListLength = 5;
        public const int ChartMonths = 12;

        public async Task<DashboardDto> ReadAsync(DateOnly today, CancellationToken cancellationToken)
        {
            DateOnly firstRecentDay = today.AddDays(1 - RecentDays);

            var products = await context.Product
                                        .AsNoTracking()
                                        .OrderBy(p => p.Name)
                                        .Select(p => new
                                        {
                                            p.Id,
                                            p.Name,
                                            p.NutritionInformation.Energy.Kilocalorie,
                                            Particulars = new LabelParticulars(p.WineInformation.Category, p.WineInformation.SugarContent, p.WineInformation.Alcohol, p.Volume, p.FoodBusinessOperator.Type, p.FoodBusinessOperator.Address),
                                            p.Logistics.Ean,
                                            p.UpdatedOn,
                                            ImageId = p.Images.OrderBy(i => i.Width).Select(i => (Guid?)i.Id).FirstOrDefault(),
                                            IngredientIds = p.ProductIngredients.Select(pi => pi.IngredientId).ToList(),
                                        })
                                        .ToListAsync(cancellationToken);

            HashSet<Guid> usedIngredientIds = products.SelectMany(p => p.IngredientIds).ToHashSet();
            Dictionary<Guid, UntranslatedIngredient> untranslated = (await context.Ingredient
                                                                                  .AsNoTracking()
                                                                                  .Where(i => usedIngredientIds.Contains(i.Id))
                                                                                  .ToListAsync(cancellationToken))
                                                                   .Select(Untranslated)
                                                                   .OfType<UntranslatedIngredient>()
                                                                   .ToDictionary(i => i.Id);

            List<IncompleteLabel> incomplete = products.Select(p =>
                {
                    List<UntranslatedIngredient> missing = p.IngredientIds.Where(untranslated.ContainsKey).Select(id => untranslated[id]).ToList();
                    List<LabelGap> gaps = LegalGaps(p.Particulars).Concat(Gaps(p.Kilocalorie, p.IngredientIds.Count, missing.Count, p.ImageId != null, p.Ean)).ToList();
                    return new IncompleteLabel(p.Id, p.Name, p.ImageId, gaps, missing);
                })
                .Where(label => label.Gaps.Count > 0)
                .ToList();

            List<RecentProduct> recentlyChanged = products.OrderByDescending(p => p.UpdatedOn)
                                                          .Take(ListLength)
                                                          .Select(p => new RecentProduct(p.Id, p.Name, p.ImageId, p.UpdatedOn))
                                                          .ToList();

            var visits = await context.LabelVisit
                                      .GroupBy(v => v.ProductId)
                                      .Select(g => new
                                      {
                                          ProductId = g.Key,
                                          Recent = g.Where(v => v.Day >= firstRecentDay).Sum(v => v.Count),
                                          Total = g.Sum(v => v.Count),
                                      })
                                      .ToListAsync(cancellationToken);

            var byId = products.ToDictionary(p => p.Id);
            List<VisitedLabel> mostVisited = visits.Where(v => v.Recent > 0 && byId.ContainsKey(v.ProductId))
                                                   .OrderByDescending(v => v.Recent)
                                                   .ThenByDescending(v => v.Total)
                                                   .ThenBy(v => byId[v.ProductId].Name, StringComparer.CurrentCulture)
                                                   .Take(ListLength)
                                                   .Select(v => new VisitedLabel(v.ProductId, byId[v.ProductId].Name, byId[v.ProductId].ImageId, v.Recent, v.Total))
                                                   .ToList();

            DateOnly firstMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(1 - ChartMonths);
            var visitsByMonth = await context.LabelVisit
                                             .Where(v => v.Day >= firstMonth && v.Day <= today)
                                             .GroupBy(v => new { v.Day.Year, v.Day.Month })
                                             .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Sum(v => v.Count) })
                                             .ToListAsync(cancellationToken);
            List<MonthlyVisits> monthly = Enumerable.Range(0, ChartMonths)
                                                    .Select(offset => firstMonth.AddMonths(offset))
                                                    .Select(month => new MonthlyVisits(month, visitsByMonth.Where(v => v.Year == month.Year && v.Month == month.Month).Sum(v => v.Count)))
                                                    .ToList();

            return new DashboardDto(
                products.Count,
                await context.Ingredient.CountAsync(cancellationToken),
                await context.Ingredient.CountAsync(i => i.Custom, cancellationToken),
                RecentDays,
                visits.Sum(v => v.Recent),
                visits.Sum(v => v.Total),
                monthly,
                recentlyChanged,
                incomplete,
                mostVisited);
        }

        /// <summary>The compulsory particulars of Article 40 of Delegated Regulation (EU) 2019/33 the e-label repeats; saving does not require them.</summary>
        private sealed record LabelParticulars(WineCategory? Category, WineSugarContent? SugarContent, float? Alcohol, float? Volume, FoodBusinessOperatorType OperatorType, string? OperatorAddress);

        private static IEnumerable<LabelGap> LegalGaps(LabelParticulars particulars)
        {
            if (particulars.Category is null)
                yield return LabelGap.NoCategory;

            if (particulars.Alcohol is null)
                yield return LabelGap.NoAlcohol;

            if (particulars.Volume is null)
                yield return LabelGap.NoVolume;

            if (particulars.OperatorType == FoodBusinessOperatorType.None || string.IsNullOrWhiteSpace(particulars.OperatorAddress))
                yield return LabelGap.NoOperator;

            if (particulars.SugarContent is null && particulars.Category is WineCategory.SparklingWine or WineCategory.QualitySparklingWine or WineCategory.QualityAromaticSparklingWine or WineCategory.AeratedSparklingWine)
                yield return LabelGap.NoSugarContent;
        }

        private static IEnumerable<LabelGap> Gaps(float kilocalorie, int ingredients, int untranslatedIngredients, bool hasImage, ulong? ean)
        {
            // Every nutrient may truly be zero in a wine, but its energy never is, so zero kcal means it was never filled in.
            if (kilocalorie <= 0)
                yield return LabelGap.NoEnergy;

            if (ingredients == 0)
                yield return LabelGap.NoIngredients;

            if (untranslatedIngredients > 0)
                yield return LabelGap.MissingTranslations;

            if (!hasImage)
                yield return LabelGap.NoImage;

            if (ean is null)
                yield return LabelGap.NoEan;
        }

        /// <summary>The languages in which the label would fall back to the stored name, as the list of ingredients chooses it.</summary>
        private UntranslatedIngredient? Untranslated(Ingredient ingredient)
        {
            if (producer.Value.IngredientListFormat == IngredientListForCategoryFormat.ENumber && ingredient.ENumber != null)
                return null;

            List<string> languages = LocalizableStrings.LanguageCodes()
                                                       .Where(language => string.IsNullOrWhiteSpace(glossary.FindIngredientName(ingredient.Name, language))
                                                                       && string.IsNullOrWhiteSpace(ingredient.LocalizableStrings.GetLocalized(language)))
                                                       .Order(StringComparer.Ordinal)
                                                       .ToList();

            return languages.Count == 0 ? null : new UntranslatedIngredient(ingredient.Id, ingredient.Name, languages);
        }
    }
}
