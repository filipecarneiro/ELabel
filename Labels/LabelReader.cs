using ELabel.Data;
using ELabel.Extensions;
using ELabel.Mappings;
using ELabel.Models;
using ELabel.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ELabel.Labels
{
    /// <summary>A label as the public page shows it, with the stored images the PDF embeds.</summary>
    public sealed record LabelRead(LabelDto Label, IReadOnlyList<Image> Images);

    /// <summary>
    /// Reads a product as its label, for the public page and the PDF alike.
    /// </summary>
    public sealed class LabelReader(ApplicationDbContext context, IOptions<Producer> producer, IBaseUrlProvider baseUrlProvider)
    {
        public async Task<LabelRead?> ReadAsync(Guid id, CancellationToken cancellationToken)
        {
            Product? product = await context.Product
                                            .Include(p => p.Images.OrderBy(i => i.Width))
                                            .Include(p => p.ProductIngredients.OrderBy(pi => pi.Order))
                                            .ThenInclude(pi => pi.Ingredient)
                                            .AsSplitQuery()
                                            .AsNoTracking()
                                            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

            if (product == null)
                return null;

            LabelDto label = product.ToLabelDto();

            if (label.FoodBusinessOperator != null && string.IsNullOrWhiteSpace(label.FoodBusinessOperator.Name))
                label.FoodBusinessOperator.Name = producer.Value.Name;

            label.PackagingOperator = product.PackagingOperator.Resolve(label.FoodBusinessOperator);

            string baseUrl = baseUrlProvider.GetBaseUrl();
            label.LabelUrl = product.GetAbsoluteLabelUrl(baseUrl, false, false);
            label.ShareImageUrl = baseUrl + "/img/icon.png";

            return new LabelRead(label, product.Images.ToList());
        }
    }
}
