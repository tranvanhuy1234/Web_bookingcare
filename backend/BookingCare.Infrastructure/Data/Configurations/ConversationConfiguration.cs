using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("Conversations", table =>
        {
            table.HasCheckConstraint("CK_Conversations_Type", "[Type] BETWEEN 0 AND 2");
            table.HasCheckConstraint("CK_Conversations_AppointmentRequired", "[Type] <> 1 OR [AppointmentId] IS NOT NULL");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("bigint").IsRequired();
        builder.Property(x => x.Type).HasColumnType("int").HasConversion<int>().IsRequired();
        builder.Property(x => x.AppointmentId).HasColumnType("int").IsRequired(false);
        builder.Property(x => x.CreatedByUserId).HasColumnType("int").IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsUnicode().IsRequired(false);
        builder.Property(x => x.IsActive).HasColumnType("bit").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.LastMessageAt).HasColumnType("datetime2").IsRequired(false);
        builder.HasIndex(x => x.AppointmentId).HasDatabaseName("IX_Conversations_AppointmentId").IsUnique().HasFilter("[Type] = 1 AND [AppointmentId] IS NOT NULL");
        builder.HasOne(x => x.Appointment).WithMany(x => x.Conversations).HasForeignKey(x => x.AppointmentId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Conversations_Appointments_AppointmentId");
        builder.HasOne(x => x.CreatedByUser).WithMany(x => x.CreatedConversations).HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Conversations_Users_CreatedByUserId");
    }
}
