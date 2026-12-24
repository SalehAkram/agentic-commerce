using AgenticCommerce.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgenticCommerce.Infra.Configurations;

public sealed class ConversationMessageConfiguration : IEntityTypeConfiguration<ConversationMessage>
{
    public void Configure(EntityTypeBuilder<ConversationMessage> builder)
    {
        builder.ToTable("ConversationMessages", table =>
        {
            table.HasCheckConstraint("CK_ConversationMessages_SequenceNumber", "[SequenceNumber] > 0");
            table.HasCheckConstraint("CK_ConversationMessages_Role", "[Role] IN ('user', 'assistant', 'tool')");
        });
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id).UseIdentityColumn();
        builder.Property(message => message.Role).IsRequired().HasMaxLength(16).IsUnicode(false);
        builder.Property(message => message.Content).IsRequired();
        builder.Property(message => message.ToolName).HasMaxLength(100).IsUnicode(false);
        builder.HasIndex(message => new { message.ConversationId, message.SequenceNumber }).IsUnique();
    }
}
