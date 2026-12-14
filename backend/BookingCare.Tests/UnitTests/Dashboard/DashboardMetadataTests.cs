using System.Reflection;
using BookingCare.API.Controllers;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.DTOs.Dashboard;
using BookingCare.Application.Models.Statistics;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.Tests.UnitTests.Dashboard;
public sealed class DashboardMetadataTests
{
    static AppDbContext Db()=>new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=localhost;Database=MetadataOnly;Integrated Security=True;TrustServerCertificate=True;").Options);
    [Theory][InlineData(AppointmentActor.Doctor,"[DoctorId]")][InlineData(AppointmentActor.Patient,"[PatientId]")]
    public void Scoped_query_filters_in_sql_and_preserves_historical_appointments(AppointmentActor role,string column)
    {
        using var db=Db();var repo=new StatisticsRepository(db);
        var source=(IQueryable<Appointment>)typeof(StatisticsRepository).GetMethod("DashboardSource",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(repo,[new DashboardScope(role,21)])!;
        var sql=source.Select(a=>a.Id).ToQueryString();Assert.Contains(column,sql);Assert.DoesNotContain("[IsDeleted]",sql);
        Assert.Equal(System.Data.ConnectionState.Closed,db.Database.GetDbConnection().State);
    }
    [Theory][InlineData("DashboardStatuses")][InlineData("DashboardDays")][InlineData("DashboardSpecialties")]
    public void Production_aggregate_queries_translate_without_database(string name)
    {
        using var db=Db();var repo=new StatisticsRepository(db);
        var source=(IQueryable)typeof(StatisticsRepository).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(repo,[new DashboardScope(AppointmentActor.Doctor,21),new DateOnly(2026,12,1),new DateOnly(2026,12,31)])!;
        var sql=source.ToQueryString();Assert.Contains("GROUP BY",sql);Assert.Contains("COUNT(",sql);Assert.Contains("WorkDate",sql);Assert.Contains("DoctorId",sql);
        Assert.DoesNotContain("[Reason]",sql);Assert.DoesNotContain("[PhoneNumber]",sql);
        if(name=="DashboardSpecialties"){Assert.Contains("TOP",sql);Assert.Contains("ORDER BY",sql);}
        Assert.Equal(System.Data.ConnectionState.Closed,db.Database.GetDbConnection().State);
    }
    [Fact]public void Upcoming_query_is_server_filtered_ordered_bounded_and_minimal()
    {
        using var db=Db();var repo=new StatisticsRepository(db);
        var source=(IQueryable<DashboardUpcoming>)typeof(StatisticsRepository).GetMethod("DashboardUpcoming",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(repo,[new DashboardScope(AppointmentActor.Patient,11),new DateOnly(2026,12,11),new TimeOnly(8,0)])!;
        var sql=source.ToQueryString();Assert.Contains("TOP",sql);Assert.Contains("ORDER BY",sql);Assert.Contains("[Status]",sql);Assert.Contains("[PatientId]",sql);
        Assert.DoesNotContain("[Reason]",sql);Assert.DoesNotContain("[FullName]",sql);Assert.DoesNotContain("[PasswordHash]",sql);
    }
    [Theory][InlineData(AppointmentActor.Doctor,null)][InlineData(AppointmentActor.Patient,0)][InlineData(AppointmentActor.Admin,11)]
    public void Repository_scope_fails_closed_for_invalid_profile_combination(AppointmentActor role,int? id)
    {
        using var db=Db();var repo=new StatisticsRepository(db);
        var e=Assert.Throws<TargetInvocationException>(()=>typeof(StatisticsRepository).GetMethod("DashboardSource",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(repo,[new DashboardScope(role,id)]));
        Assert.IsType<InvalidOperationException>(e.InnerException);
    }
    [Fact]public void Three_endpoints_have_explicit_role_policies_and_only_gets()
    {
        var methods=typeof(DashboardController).GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly);
        Assert.Equal(3,methods.Length);
        foreach(var m in methods){Assert.NotNull(m.GetCustomAttribute<HttpGetAttribute>());Assert.Equal(m.Name+"Only",m.GetCustomAttribute<AuthorizeAttribute>()!.Policy);}
        Assert.DoesNotContain(typeof(DashboardQuery).GetProperties(),p=>p.Name is "DoctorId" or "PatientId" or "UserId");
    }
}
