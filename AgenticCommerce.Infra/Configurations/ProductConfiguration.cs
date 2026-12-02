using AgenticCommerce.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgenticCommerce.Infra.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products");

            builder.HasKey(product => product.Id);
            builder.Property(product => product.Version).IsRowVersion();

            builder.Property(product => product.Id)
                .ValueGeneratedOnAdd();

            builder.Property(product => product.Name)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(product => product.Description)
                .IsRequired()
                .HasMaxLength(2000);

            builder.Property(product => product.Price)
                .HasPrecision(18, 2);

            builder.Property(product => product.StockQuantity)
                .IsRequired();
        }
    }
}
