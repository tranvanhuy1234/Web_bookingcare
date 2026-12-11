using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("Messages", table =>
        {
            table.HasCheckConstraint("CK_Messages_MessageType", "[MessageType] BETWEEN 0 AND 3");
            table.HasCheckConstraint("CK_Messages_AttachmentSize", "[AttachmentSize] IS NULL OR [AttachmentSize] >= 0");
            table.HasCheckConstraint("CK_Messages_TextContent", "[MessageType] <> 0 OR ([Content] IS NOT NULL AND LEN(LTRIM(RTRIM([Content]))) > 0)");
            table.HasCheckConstraint("CK_Messages_Attachment", "[MessageType] NOT IN (1, 2) OR ([AttachmentUrl] IS NOT NULL AND LEN(LTRIM(RTRIM([AttachmentUrl]))) > 0 AND [AttachmentName] IS NOT NULL AND LEN(LTRIM(RTRIM([AttachmentName]))) > 0 AND [AttachmentSize] IS NOT NULL AND [AttachmentSize] >= 0 AND [AttachmentContentType] IS NOT NULL AND LEN(LTRIM(RTRIM([AttachmentContentType]))) > 0)");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("bigint").IsRequired();
        builder.Property(x => x.ConversationId).HasColumnType("bigint").IsRequired();
        builder.Property(x => x.SenderId).HasColumnType("int").IsRequired();
        builder.Property(x => x.ClientMessageId).HasColumnType("uniqueidentifier").IsRequired();
        builder.Property(x => x.MessageType).HasColumnType("int").HasConversion<int>().IsRequired();
        builder.Property(x => x.Content).HasColumnType("nvarchar(max)").IsRequired(false);
        builder.Property(x => x.AttachmentUrl).HasMaxLength(1000).IsUnicode().IsRequired(false);
        builder.Property(x => x.AttachmentName).HasMaxLength(255).IsUnicode().IsRequired(false);
        builder.Property(x => x.AttachmentSize).HasColumnType("bigint").IsRequired(false);
        builder.Property(x => x.AttachmentContentType).HasMaxLength(100).IsUnicode().IsRequired(false);
        builder.Property(x => x.ReplyToMessageId).HasColumnType("bigint").IsRequired(false);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.EditedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.IsDeleted).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.DeletedAt).HasColumnType("datetime2").IsRequired(false);
        // Alternate key cũng phục vụ truy vấn theo ConversationId, Id; không tạo index trùng.
        builder.HasAlternateKey(x => new { x.ConversationId, x.Id }).HasName("AK_Messages_ConversationId_Id");
        builder.HasIndex(x => new { x.SenderId, x.ClientMessageId }).HasDatabaseName("IX_Messages_SenderId_ClientMessageId").IsUnique();
        builder.HasOne(x => x.Conversation).WithMany(x => x.Messages).HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Messages_Conversations_ConversationId");
        builder.HasOne(x => x.Sender).WithMany(x => x.SentMessages).HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Messages_Users_SenderId");
        builder.HasOne(x => x.SenderMembership).WithMany(x => x.SentMessages).HasForeignKey(x => new { x.ConversationId, x.SenderId }).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Messages_ConversationMembers_ConversationId_SenderId");
        builder.HasOne(x => x.ReplyToMessage).WithMany(x => x.Replies).HasForeignKey(x => new { x.ConversationId, x.ReplyToMessageId }).HasPrincipalKey(x => new { x.ConversationId, x.Id }).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Messages_Messages_ConversationId_ReplyToMessageId");
    }
}
