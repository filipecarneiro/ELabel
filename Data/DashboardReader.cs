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
                                            p.Logistics.Ean,
                                            HasImage = p.Images.Any(),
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
                    List<LabelGap> gaps = Gaps(p.Kilocalorie, p.IngredientIds.Count, missing.Count, p.HasImage, p.Ean).ToList();
                    return new IncompleteLabel(p.Id, p.Name, gaps, missing);
                })
                .Where(label => label.Gaps.Count > 0)
                .ToList();

            List<RecentProduct> recentlyChanged = await context.Product
                                                               .AsNoTracking()
                                                               .OrderByDescending(p => p.UpdatedOn)
                                                               .Take(ListLength)
                                                               .Select(p => new RecentProduct(p.Id, p.Name, p.UpdatedOn, p.UpdatedBy))
                                                               .ToListAsync(cancellationToken);

            var visits = await context.LabelVisit
                                      .GroupBy(v => v.ProductId)
                                      .Select(g => new
                                      {
                                          ProductId = g.Key,
                                          Recent = g.Where(v => v.Day >= firstRecentDay).Sum(v => v.Count),
                                          Total = g.Sum(v => v.Count),
                                      })
                                      .ToListAsync(cancellationToken);

            Dictionary<Guid, string> names = products.ToDictionary(p => p.Id, p => p.Name);
            List<VisitedLabel> mostVisited = visits.Where(v => v.Recent > 0 && names.ContainsKey(v.ProductId))
                                                   .OrderByDescending(v => v.Recent)
                                                   .ThenByDescending(v => v.Total)
                                                   .ThenBy(v => names[v.ProductId], StringComparer.CurrentCulture)
                                                   .Take(ListLength)
                                                   .Select(v => new VisitedLabel(v.ProductId, names[v.ProductId], v.Recent, v.Total))
                                                   .ToList();

            return new DashboardDto(
                products.Count,
                await context.Ingredient.CountAsync(cancellationToken),
                RecentDays,
                visits.Sum(v => v.Recent),
                visits.Sum(v => v.Total),
                recentlyChanged,
                incomplete,
                mostVisited);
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
