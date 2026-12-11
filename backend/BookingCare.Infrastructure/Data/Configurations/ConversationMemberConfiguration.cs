using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class ConversationMemberConfiguration : IEntityTypeConfiguration<ConversationMember>
{
    public void Configure(EntityTypeBuilder<ConversationMember> builder)
    {
        builder.ToTable("ConversationMembers", table =>
        {
            table.HasCheckConstraint("CK_ConversationMembers_LeftAt", "[LeftAt] IS NULL OR [LeftAt] >= [JoinedAt]");
        });
        builder.HasKey(x => new { x.ConversationId, x.UserId });
        builder.Property(x => x.ConversationId).HasColumnType("bigint").IsRequired();
        builder.Property(x => x.UserId).HasColumnType("int").IsRequired();
        builder.Property(x => x.JoinedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.LeftAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.LastReadMessageId).HasColumnType("bigint").IsRequired(false);
        builder.Property(x => x.IsMuted).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.IsArchived).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        builder.HasIndex(x => x.UserId).HasDatabaseName("IX_ConversationMembers_UserId");
        builder.HasOne(x => x.Conversation).WithMany(x => x.Members).HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ConversationMembers_Conversations_ConversationId");
        builder.HasOne(x => x.User).WithMany(x => x.ConversationMemberships).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ConversationMembers_Users_UserId");
        builder.HasOne(x => x.LastReadMessage).WithMany(x => x.ReadByMembers).HasForeignKey(x => new { x.ConversationId, x.LastReadMessageId }).HasPrincipalKey(x => new { x.ConversationId, x.Id }).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ConversationMembers_Messages_ConversationId_LastReadMessageId");
    }
}
