using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingCare.Infrastructure.Data.Configurations;

public sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("Reviews", table =>
        {
            table.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5");
            table.HasCheckConstraint("CK_Reviews_ModerationStatus", "[ModerationStatus] BETWEEN 0 AND 3");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();
        builder.Property(x => x.Id).HasColumnType("int").IsRequired();
        builder.Property(x => x.AppointmentId).HasColumnType("int").IsRequired();
        builder.Property(x => x.Rating).HasColumnType("int").IsRequired();
        builder.Property(x => x.Comment).HasMaxLength(2000).IsUnicode().IsRequired(false);
        builder.Property(x => x.DoctorReply).HasMaxLength(2000).IsUnicode().IsRequired(false);
        builder.Property(x => x.RepliedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.ModerationStatus).HasColumnType("int").HasConversion<int>().IsRequired();
        builder.Property(x => x.ModeratedByUserId).HasColumnType("int").IsRequired(false);
        builder.Property(x => x.ModeratedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.ModerationReason).HasMaxLength(500).IsUnicode().IsRequired(false);
        builder.Property(x => x.IsDeleted).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        builder.Property(x => x.DeletedAt).HasColumnType("datetime2").IsRequired(false);
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnType("datetime2").IsRequired(false);
        builder.HasIndex(x => x.AppointmentId).HasDatabaseName("IX_Reviews_AppointmentId").IsUnique();
        builder.HasOne(x => x.Appointment).WithOne(x => x.Review).HasForeignKey<Review>(x => x.AppointmentId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Reviews_Appointments_AppointmentId");
        builder.HasOne(x => x.ModeratedByUser).WithMany(x => x.ModeratedReviews).HasForeignKey(x => x.ModeratedByUserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Reviews_Users_ModeratedByUserId");
    }
}
