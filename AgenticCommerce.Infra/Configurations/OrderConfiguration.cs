using AgenticCommerce.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgenticCommerce.Infra.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).ValueGeneratedNever();
        builder.Property(order => order.CreatedAtUtc).IsRequired();
        builder.Property(order => order.Currency).IsRequired().HasMaxLength(3).IsUnicode(false);
        builder.Property(order => order.Version).IsRowVersion();
        builder.Ignore(order => order.TotalPrice);

        builder.HasOne<Customer>().WithMany().HasForeignKey(order => order.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Basket>().WithMany().HasForeignKey(order => order.BasketId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(order => order.BasketId).IsUnique();

        builder.HasMany(order => order.Items).WithOne().HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(order => order.Items).HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
