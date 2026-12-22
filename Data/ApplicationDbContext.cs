using ELabel.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ELabel.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        private readonly IHttpContextAccessor _contextAccessor;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IHttpContextAccessor contextAccessor)
            : base(options)
        {
            _contextAccessor = contextAccessor;
        }

        public DbSet<Product> Product { get; set; }
        public DbSet<Image> Image { get; set; }

        public DbSet<Ingredient> Ingredient { get; set; }

        public DbSet<ProductIngredient> ProductIngredient { get; set; }

        public DbSet<LabelVisit> LabelVisit { get; set; }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ApplyAuditing();
            return base.SaveChangesAsync(cancellationToken);
        }

        private void ApplyAuditing()
        {
            var modifiedEntries = ChangeTracker.Entries()
                                               .Where(x => x.Entity is IAuditableEntity &&
                                                     (x.State == EntityState.Added || x.State == EntityState.Modified));

            DateTime now = DateTime.UtcNow;
            string? userName = _contextAccessor.HttpContext?.User.Identity?.Name;

            foreach (var entry in modifiedEntries)
            {
                IAuditableEntity? entity = entry.Entity as IAuditableEntity;
                if (entity != null)
                {
                    if (entry.State == EntityState.Added)
                    {
                        entity.CreatedBy = userName ?? "system";
                        entity.CreatedOn = now;
                    }
                    else
                    {
                        base.Entry(entity).Property(x => x.CreatedBy).IsModified = false;
                        base.Entry(entity).Property(x => x.CreatedOn).IsModified = false;
                    }

                    entity.UpdatedBy = userName ?? "system";
                    entity.UpdatedOn = now;
                }
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Product>()
                .HasMany(e => e.Ingredients)
                .WithMany(e => e.Products)
                .UsingEntity<ProductIngredient>(
                    // Deleting an ingredient must never silently change the labels that list it.
                    ingredient => ingredient.HasOne(pi => pi.Ingredient)
                                            .WithMany(i => i.ProductIngredients)
                                            .HasForeignKey(pi => pi.IngredientId)
                                            .OnDelete(DeleteBehavior.Restrict),
                    product => product.HasOne(pi => pi.Product)
                                      .WithMany(p => p.ProductIngredients)
                                      .HasForeignKey(pi => pi.ProductId)
                                      .OnDelete(DeleteBehavior.Cascade));

            // The public label URL resolves by SKU, so two products must never share one.
            modelBuilder.Entity<Product>().OwnsOne(
                product => product.Logistics, builder =>
                {
                    builder.HasIndex(logistics => logistics.Sku).IsUnique();
                });

            modelBuilder.Entity<LabelVisit>()
                .HasOne(visit => visit.Product)
                .WithMany()
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Ingredient>().OwnsOne(
                ingredient => ingredient.LocalizableStrings, builder =>
                {
                    builder.ToJson();
                });
        }
    }
}
