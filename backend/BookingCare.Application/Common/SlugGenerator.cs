using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Common;
namespace BookingCare.Application.Common;
public sealed class SlugGenerator : ISlugGenerator
{
    public string Generate(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ValidationException("Tên không tạo được Slug hợp lệ.");
        var text = name.Trim().Replace('đ','d').Replace('Đ','D').Normalize(NormalizationForm.FormD);
        var ascii = new StringBuilder();
        foreach (var c in text)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) ascii.Append(c);
        var slug = Regex.Replace(ascii.ToString().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
        if (slug.Length > 150) slug = slug[..150].TrimEnd('-');
        if (slug.Length == 0) throw new ValidationException("Tên không tạo được Slug hợp lệ.");
        return slug;
    }
}

