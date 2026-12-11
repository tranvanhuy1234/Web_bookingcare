using System.Data.Common;
using System.Net;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BookingCare.Tests.IntegrationTests.Authentication;

[Collection("SqlServer")]
public sealed class RegistrationAtomicityTests(SqlServerFixture fixture)
{
    private sealed class FailPatientCommand : DbCommandInterceptor
    {
        public bool UserInsertExecuted { get; private set; }
        public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
            DbDataReader result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO [Users]", StringComparison.Ordinal)) UserInsertExecuted = true;
            return ValueTask.FromResult(result);
        }
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData,
            InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO [Patients]", StringComparison.Ordinal))
                throw new InvalidOperationException("Synthetic patient write failure");
            return ValueTask.FromResult(result);
        }
    }

    [SqlServerFact]
    public async Task PatientWriteFailureRollsBackTheAlreadyInsertedUser()
    {
        var failure = new FailPatientCommand();
        await using var factory = new AuthTestFactory(fixture) { AdditionalInterceptor = failure };
        using var client = factory.Client();
        var email = Guid.NewGuid().ToString("N") + "@example.invalid";
        var response = await AuthTestFactory.SendAsync(client, "register",
            new RegisterRequest("Synthetic rollback", email, null, AuthTestFactory.Password, AuthTestFactory.Password));
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.True(failure.UserInsertExecuted);
        await using var verify = fixture.CreateContext();
        Assert.False(await verify.Users.AnyAsync(x => x.Email == email));
        Assert.Empty(factory.Mail.Messages);
        Assert.DoesNotContain("Synthetic patient write failure", await response.Content.ReadAsStringAsync());
    }
}
