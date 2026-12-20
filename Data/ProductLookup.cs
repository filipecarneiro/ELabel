using Microsoft.EntityFrameworkCore;

namespace ELabel.Data
{
    /// <summary>
    /// Queries on the product codes printed on a bottle: the SKU, the EAN and the product id.
    /// </summary>
    public static class ProductLookup
    {
        /// <summary>
        /// Resolves the code of a public label URL, trying the SKU, then the EAN, then the product id.
        /// </summary>
        public static async Task<Guid?> FindLabelProductIdAsync(this ApplicationDbContext context, string code, CancellationToken cancellationToken = default)
        {
            Guid? id = await context.Product
                                    .Where(p => p.Logistics.Sku == code)
                                    .Select(p => (Guid?)p.Id)
                                    .FirstOrDefaultAsync(cancellationToken);

            if (id is not null)
                return id;

            if (ulong.TryParse(code, out ulong ean))
            {
                id = await FindLatestVintageByEanAsync(context, ean, cancellationToken);

                if (id is not null)
                    return id;
            }

            if (Guid.TryParse(code, out Guid guid))
            {
                return await context.Product
                                    .Where(p => p.Id == guid)
                                    .Select(p => (Guid?)p.Id)
                                    .FirstOrDefaultAsync(cancellationToken);
            }

            return null;
        }

        /// <summary>
        /// Producers keep the EAN when only the vintage changes, so several products may share it.
        /// </summary>
        public static Task<Guid?> FindLatestVintageByEanAsync(this ApplicationDbContext context, ulong ean, CancellationToken cancellationToken = default)
        {
            return context.Product
                          .Where(p => p.Logistics.Ean == ean)
                          .OrderByDescending(p => p.WineInformation.Vintage)
                          .ThenByDescending(p => p.UpdatedOn)
                          .ThenBy(p => p.Id)
                          .Select(p => (Guid?)p.Id)
                          .FirstOrDefaultAsync(cancellationToken);
        }

        public static Task<bool> IsSkuInUseAsync(this ApplicationDbContext context, string? sku, Guid? exceptProductId = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sku))
                return Task.FromResult(false);

            return context.Product.AnyAsync(p => p.Logistics.Sku == sku && p.Id != exceptProductId, cancellationToken);
        }
    }
}
