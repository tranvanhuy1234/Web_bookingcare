using System.Reflection;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure;
using BookingCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BookingCare.Tests.IntegrationTests.DependencyInjection;

public sealed class RepositoryDependencyInjectionTests
{
    private static ServiceCollection Services() => (ServiceCollection)new ServiceCollection().AddInfrastructure(
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=DiModelOnly;Integrated Security=True;TrustServerCertificate=True;"
        }).Build());

    public static TheoryData<Type> SpecificContracts => new()
    {
        typeof(IUserRepository),
        typeof(IRoleRepository),
        typeof(IRefreshTokenRepository),
        typeof(IPasswordResetTokenRepository),
        typeof(ISpecialtyRepository),
        typeof(IDoctorRepository),
        typeof(IPatientRepository),
        typeof(IDoctorScheduleRepository),
        typeof(ITimeSlotRepository),
        typeof(IAppointmentRepository),
        typeof(IAppointmentStatusHistoryRepository),
        typeof(INotificationRepository),
        typeof(IReviewRepository),
        typeof(IConversationRepository),
        typeof(IMessageRepository),
        typeof(IAuditLogRepository),
        typeof(IStatisticsRepository),
    };

    [Theory]
    [MemberData(nameof(SpecificContracts))]
    public async Task EverySpecificRepositoryIsScopedAndSharesTheScopeContext(Type contract)
    {
        var services = Services();
        Assert.Equal(ServiceLifetime.Scoped, services.Single(x => x.ServiceType == contract).Lifetime);
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        await using var first = provider.CreateAsyncScope();
        await using var second = provider.CreateAsyncScope();
        var repository = first.ServiceProvider.GetRequiredService(contract);
        Assert.Same(repository, first.ServiceProvider.GetRequiredService(contract));
        Assert.NotSame(repository, second.ServiceProvider.GetRequiredService(contract));
        var context = first.ServiceProvider.GetRequiredService<AppDbContext>();
        var contextProperty = repository.GetType().GetProperty("Context", BindingFlags.Instance | BindingFlags.NonPublic);
        var actual = contextProperty?.GetValue(repository) ?? repository.GetType()
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic).Single(field => field.FieldType == typeof(AppDbContext)).GetValue(repository);
        Assert.Same(context, actual);
        Assert.NotSame(context, second.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    [Fact]
    public async Task GenericRegistrationDoesNotBypassProtectedContractsAndUnitOfWorkIsScoped()
    {
        var services = Services();
        Assert.DoesNotContain(services, x => x.ServiceType == typeof(IRepository<,>) || x.ServiceType == typeof(IWriteRepository<>));
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        await using var scope = provider.CreateAsyncScope();
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IReadRepository<Role, int>>());
        Assert.Null(scope.ServiceProvider.GetService<IRepository<User, int>>());
        Assert.Null(scope.ServiceProvider.GetService<IRepository<Appointment, int>>());
        Assert.Null(scope.ServiceProvider.GetService<IRepository<AuditLog, long>>());
        Assert.Null(scope.ServiceProvider.GetService<IRepository<AppointmentStatusHistory, long>>());
        var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        Assert.Same(unit, scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
        Assert.Equal(ServiceLifetime.Scoped, services.Single(x => x.ServiceType == typeof(IUnitOfWork)).Lifetime);
        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IUserRepository>());
    }

    [Fact]
    public void ApplicationAndDomainHaveNoEfDependencyAndContractsExposeNoQueryable()
    {
        Assert.DoesNotContain(typeof(User).Assembly.GetReferencedAssemblies(), x => x.Name!.StartsWith("Microsoft.EntityFrameworkCore"));
        Assert.DoesNotContain(typeof(IUserRepository).Assembly.GetReferencedAssemblies(), x => x.Name!.StartsWith("Microsoft.EntityFrameworkCore"));
        bool ContainsQueryable(Type type) => type == typeof(IQueryable) ||
            (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(IQueryable<>) || type.GetGenericArguments().Any(ContainsQueryable)));
        var contracts = typeof(IUserRepository).Assembly.GetTypes().Where(x => x.IsInterface && x.Namespace!.Contains("Interfaces.Repositories"));
        Assert.All(contracts.SelectMany(x => x.GetMethods()), method => Assert.False(ContainsQueryable(method.ReturnType)));
        foreach (var append in new[] { typeof(IAuditLogRepository), typeof(IAppointmentStatusHistoryRepository) })
        {
            var methods = append.GetInterfaces().Append(append).SelectMany(x => x.GetMethods());
            Assert.DoesNotContain(methods, method => method.Name is "Update" or "UpdateRange" or "Remove" or "RemoveRange");
        }
    }
}
