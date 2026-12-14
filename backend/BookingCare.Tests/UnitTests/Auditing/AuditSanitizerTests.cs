using System.Text.Json;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Auditing;
namespace BookingCare.Tests.UnitTests.Auditing;
public sealed class AuditSanitizerTests
{
    readonly AuditDataSanitizer sanitizer=new(new());
    [Theory]
    [InlineData("User","Password")][InlineData("User","PasswordHash")][InlineData("User","Email")][InlineData("User","PhoneNumber")]
    [InlineData("User","AccessToken")][InlineData("User","RefreshToken")][InlineData("User","TokenHash")]
    [InlineData("Patient","DateOfBirth")][InlineData("Patient","Address")][InlineData("Patient","EmergencyContactPhone")]
    [InlineData("Appointment","Reason")][InlineData("Appointment","CancellationReason")][InlineData("Review","Comment")]
    [InlineData("Review","DoctorReply")][InlineData("Review","ModerationReason")][InlineData("Message","Content")]
    [InlineData("Message","AttachmentUrl")][InlineData("Message","AttachmentName")][InlineData("RefreshToken","TokenHash")]
    [InlineData("UnknownFutureEntity","NewProperty")]
    public void Unknown_or_sensitive_values_are_never_serialized(string entity,string property)
    {
        var json=JsonSerializer.Serialize(new Dictionary<string,object>{{property,"SENSITIVE-VALUE"}});
        Assert.DoesNotContain("SENSITIVE",sanitizer.Snapshot(entity,json));Assert.DoesNotContain(property,sanitizer.Snapshot(entity,json));
    }
    [Theory][InlineData("not json")][InlineData("\"a\"")][InlineData("[1]")][InlineData("{\"a\":{\"b\":{\"c\":{\"d\":{\"e\":1}}}}}")]
    public void Unsafe_historical_json_returns_valid_omission_marker(string json)
    {using var result=JsonDocument.Parse(sanitizer.Snapshot("User",json)!);Assert.True(result.RootElement.GetProperty("_omitted").GetBoolean());}
    [Fact]public void Oversize_snapshot_remains_valid_json()
    {
        var s=new AuditDataSanitizer(new(){MaxSnapshotBytes=128});
        using var doc=JsonDocument.Parse(s.Snapshot("Specialty",JsonSerializer.Serialize(new{Name=new string('x',500)}))!);
        Assert.True(doc.RootElement.GetProperty("_omitted").GetBoolean());
    }
    [Fact]public void Allowlisted_boolean_enum_and_changed_names_survive_without_values()
    {
        var result=sanitizer.Snapshot("Review","{\"Rating\":5,\"ModerationStatus\":\"Published\",\"IsDeleted\":false,\"ChangedFields\":[\"DoctorReply\",\"PasswordHash\"],\"Comment\":\"SECRET\"}");
        Assert.Contains("Published",result);Assert.Contains("DoctorReply",result);Assert.DoesNotContain("PasswordHash",result);Assert.DoesNotContain("SECRET",result);
    }
    [Fact]public void Malformed_types_do_not_crash_or_return_raw_data()
    {
        Assert.Equal("{}",sanitizer.Snapshot("DoctorSchedule","{\"SlotCount\":\"secret\"}"));
        Assert.Equal("{}",sanitizer.Snapshot("User","{\"IsActive\":\"secret\"}"));
        Assert.Null(sanitizer.Snapshot("User",null));
    }
    [Theory][InlineData("0")][InlineData("-1")][InlineData("secret-token")][InlineData("1?token=secret")][InlineData("9223372036854775808")]
    public void Entity_identity_is_numeric_or_defined_composite(string value)=>Assert.Null(sanitizer.EntityId(value));
    [Fact]public void Decimal_extremes_and_nested_historical_data_do_not_escape_validation()
    {
        Assert.Equal("{}",sanitizer.Snapshot("Doctor","{\"ConsultationFee\":-79228162514264337593543950335}"));
        Assert.Equal("{}",sanitizer.Snapshot("User","{\"IsActive\":{\"Password\":\"secret\"}}"));
        var ua=sanitizer.UserAgent("Mozilla/5.0 Chrome/131.0.0.0 arbitrary-private-string token=secret");
        Assert.Equal("Mozilla/5.0 Chrome/131.0.0.0",ua);
    }
    [Fact]public void Composite_keys_and_bigint_are_lossless()
    {Assert.Equal("9007199254740993",sanitizer.EntityId("9007199254740993"));Assert.Equal("UserId:10|RoleId:2",sanitizer.EntityId("UserId:10|RoleId:2"));}
    [Fact]public void Request_metadata_never_trusts_query_path_values_or_credential_useragent()
    {
        var path=sanitizer.RequestPath("/api/auth/reset-password/SECRET?token=SECRET");Assert.DoesNotContain("SECRET",path);
        var ua=sanitizer.UserAgent("Browser\r\nBearer secret-value token=another-secret "+new string('x',50));
        Assert.DoesNotContain("secret",ua);Assert.DoesNotContain(new string('x',50),ua);Assert.DoesNotContain("\n",ua);
        Assert.Null(sanitizer.CorrelationId("raw-refresh-token"));Assert.Equal(new string('a',32),sanitizer.CorrelationId(new string('a',32)));
    }
}
