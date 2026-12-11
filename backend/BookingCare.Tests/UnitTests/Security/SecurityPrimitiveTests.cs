using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Validators.Auth;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;

namespace BookingCare.Tests.UnitTests.Security;

public sealed class SecurityPrimitiveTests
{
    [Fact]
    public void PasswordHashingSupportsUnicodeAndDoesNotTrimPasswords()
    {
        var user = new User();
        var passwords = new PasswordHasher();
        const string password = "  Tiếng Việt và hoa sen  ";
        user.PasswordHash = passwords.Hash(user, password);
        Assert.NotEqual(password, user.PasswordHash);
        Assert.NotEqual(PasswordCheck.Failed, passwords.Verify(user, password));
        Assert.Equal(PasswordCheck.Failed, passwords.Verify(user, password.Trim()));
    }

    [Fact]
    public void SecureTokensAreRandom256BitAndOnlyHashesAreStable()
    {
        var generator = new SecureTokenGenerator();
        var first = generator.Generate();
        Assert.Equal(43, first.Length);
        Assert.NotEqual(first, generator.Generate());
        Assert.Equal(64, generator.Hash(first).Length);
        Assert.Equal(generator.Hash(first), generator.Hash(first));
    }

    [Theory]
    [InlineData("short", "short")]
    [InlineData("passwordpassword", "passwordpassword")]
    [InlineData("Unicode mật khẩu đủ dài", "Không giống nhau")]
    public void PasswordPolicyRejectsInvalidValues(string password, string confirm) =>
        Assert.Throws<ValidationException>(() => AuthValidation.Password(password, confirm, new AuthSettings()));

    [Fact]
    public void EmailNormalizationIsConsistent() =>
        Assert.Equal("PATIENT@EXAMPLE.INVALID", AuthValidation.NormalizeEmail(" patient@example.invalid "));
}
