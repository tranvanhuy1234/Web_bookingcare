using System.Security.Cryptography;
using BookingCare.Application.Interfaces.Common;
using BookingCare.Application.Options;
namespace BookingCare.Application.Common;
public sealed class AppointmentCodeGenerator(AppointmentOptions options) : IAppointmentCodeGenerator
{
    public string Generate(DateOnly workDate)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var suffix = new string(Enumerable.Range(0,8).Select(_ => alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)]).ToArray());
        return options.AppointmentCodePrefix + "-" + workDate.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture) + "-" + suffix;
    }
}
