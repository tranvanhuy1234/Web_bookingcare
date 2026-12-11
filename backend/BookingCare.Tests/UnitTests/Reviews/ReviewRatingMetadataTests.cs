using System.Reflection;
using System.Linq.Expressions;
using BookingCare.Application.DTOs.Profiles;
using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Services.Reviews;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.Tests.UnitTests.Reviews;
public sealed class ReviewRatingMetadataTests
{
    private static AppDbContext Context()=>new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=localhost;Database=MetadataOnly;Integrated Security=True;TrustServerCertificate=True;").Options);
    [Fact] public void Rating_query_translates_avg_count_group_and_published_filter_without_connection()
    {
        using var db=Context();var repo=new ReviewRepository(db);
        var q=(IQueryable<DoctorRatingSummaryDto>)typeof(ReviewRepository).GetMethod("SummaryQuery",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(repo,[21])!;
        var sql=q.ToQueryString();Assert.Contains("AVG(",sql);Assert.Contains("COUNT(",sql);Assert.Contains("GROUP BY",sql);Assert.Contains("[IsDeleted]",sql);Assert.Contains("[ModerationStatus]",sql);
        Assert.Equal(System.Data.ConnectionState.Closed,db.Database.GetDbConnection().State);
        var entity=db.Model.FindEntityType(typeof(Review))!;
        Assert.True(entity.GetIndexes().Single(i=>i.GetDatabaseName()=="IX_Reviews_AppointmentId").IsUnique);
        Assert.Null(entity.FindProperty("RowVersion"));Assert.Equal(2000,entity.FindProperty("Comment")!.GetMaxLength());Assert.Empty(entity.GetDeclaredQueryFilters());
    }
    [Theory][InlineData("rating","ASC")][InlineData("rating","DESC")][InlineData("reviewCount","ASC")][InlineData("reviewCount","DESC")]
    public void Doctor_aggregate_sort_and_projection_translate_before_pagination(string sort,string direction)
    {
        using var db=Context();var q=new DoctorQuery(new()){SortBy=sort,SortDirection=direction};
        var ordered=(IOrderedQueryable<Doctor>)typeof(DoctorRepository).GetMethod("Order",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,[db.Doctors.AsNoTracking(),q])!;
        var projection=(Expression<Func<Doctor,DoctorDto>>)typeof(DoctorRepository).GetField("PublicProjection",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
        var sql=ordered.Skip(10).Take(10).Select(projection).ToQueryString();
        Assert.Contains("ORDER BY",sql);Assert.Contains("OFFSET",sql);Assert.Contains("AVG(",sql);Assert.Contains("COUNT(",sql);
        Assert.True(sql.IndexOf("ORDER BY",StringComparison.Ordinal)<sql.IndexOf("OFFSET",StringComparison.Ordinal));
        Assert.Equal(System.Data.ConnectionState.Closed,db.Database.GetDbConnection().State);
    }
    [Theory][InlineData(ReviewAudience.Patient,11)][InlineData(ReviewAudience.Doctor,21)]
    public void Private_scope_is_part_of_generated_sql(ReviewAudience actor,int id)
    {
        using var db=Context();var repo=new ReviewRepository(db);
        var source=(IQueryable<Review>)typeof(ReviewRepository).GetMethod("Scoped",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(repo,[new ReviewScope(actor,id,10),false])!;
        var sql=source.ToQueryString();Assert.Contains(actor==ReviewAudience.Patient?"[PatientId]":"[DoctorId]",sql);
        Assert.Contains("[IsDeleted]",sql);if(actor==ReviewAudience.Doctor)Assert.Contains("[ModerationStatus]",sql);
    }
    [Fact] public void Review_timestamp_interceptor_preserves_monotonic_service_timestamp_without_sql()
    {
        using var db=Context();var previous=new DateTime(2099,1,1,0,0,0,DateTimeKind.Utc);
        var r=new Review{Id=100,AppointmentId=50,Rating=4,CreatedAt=previous.AddDays(-1),UpdatedAt=previous};
        db.Attach(r);r.Comment="changed";r.UpdatedAt=previous.AddTicks(1);db.ChangeTracker.DetectChanges();
        typeof(BookingCare.Infrastructure.Data.Interceptors.AuditableEntityInterceptor)
            .GetMethod("UpdateTimestamps",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,[db]);
        Assert.True(r.UpdatedAt>previous);Assert.Equal(previous.AddDays(-1),r.CreatedAt);
        Assert.Equal(System.Data.ConnectionState.Closed,db.Database.GetDbConnection().State);
    }
    [Fact] public void Public_dto_contract_has_no_patient_or_internal_moderation_fields()
    {
        var fields=typeof(PublicReviewDto).GetProperties().Select(p=>p.Name).ToArray();
        Assert.Equal(new[]{"Id","Rating","Comment","ReviewerDisplayName","DoctorReply","RepliedAt","CreatedAt","IsVerifiedReview"},fields);
        Assert.Null(DoctorRatingSummaryDto.Empty(21).AverageRating);Assert.Equal(0,DoctorRatingSummaryDto.Empty(21).TotalReviews);
    }
    [Fact] public async Task Non_public_doctor_is_not_available_through_public_summary()
    {
        var h=new ReviewHarness(){PublicEligible=false};
        await Assert.ThrowsAsync<NotFoundException>(()=>h.Ratings.GetDoctorRatingSummaryAsync(21));
        h.CurrentId=20;Assert.Equal(5,(await h.Ratings.GetDoctorRatingSummaryAsync(null)).TotalReviews);
    }
    [Theory][InlineData("Rating")][InlineData("Comment")][InlineData("DoctorReply")][InlineData("RepliedAt")][InlineData("ModerationStatus")][InlineData("ModeratedByUserId")][InlineData("ModeratedAt")][InlineData("ModerationReason")][InlineData("IsDeleted")][InlineData("DeletedAt")][InlineData("UpdatedAt")]
    public void Version_changes_with_all_content_decision_reply_and_soft_delete_fields(string field)
    {
        var h=new ReviewHarness();var token=h.Version;var p=typeof(Review).GetProperty(field)!;
        object value=field switch {"Rating"=>5,"ModerationStatus"=>Domain.Enums.ReviewModerationStatus.Published,"IsDeleted"=>true,"ModeratedByUserId"=>30,
            "RepliedAt" or "ModeratedAt" or "DeletedAt" or "UpdatedAt"=>DateTime.UtcNow,_=>"Changed"};
        p.SetValue(h.Item,value);Assert.NotEqual(token,h.Version);Assert.Equal(64,h.Version.Length);
    }
    [Fact] public void Version_is_stable_for_datetime_kind_and_rejects_malformed_input()
    {
        var h=new ReviewHarness();var version=h.Version;h.Item!.CreatedAt=DateTime.SpecifyKind(h.Item.CreatedAt,DateTimeKind.Unspecified);Assert.Equal(version,h.Version);
        Assert.Throws<ValidationException>(()=>ReviewVersion.Validate("invalid"));Assert.Throws<ValidationException>(()=>ReviewVersion.Validate(null));
    }
}
