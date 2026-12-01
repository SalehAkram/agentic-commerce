using AgenticCommerce.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgenticCommerce.Infra.Configurations;

public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("IdempotencyRecords");
        builder.HasKey(record => record.Id);
        builder.Property(record => record.Id).ValueGeneratedNever();
        builder.Property(record => record.Operation).IsRequired().HasMaxLength(100);
        builder.Property(record => record.RequestHash).IsRequired().HasMaxLength(64).IsUnicode(false);
        builder.Property(record => record.ResultJson).IsRequired().HasColumnType("nvarchar(max)");
        builder.HasIndex(record => new { record.CustomerId, record.Operation, record.IdempotencyKey }).IsUnique();
        builder.HasIndex(record => record.CreatedAtUtc);
        builder.HasOne<Customer>().WithMany().HasForeignKey(record => record.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
