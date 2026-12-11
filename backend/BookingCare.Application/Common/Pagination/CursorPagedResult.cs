namespace BookingCare.Application.Common.Pagination;

/// <summary>Latest/before trả ID giảm dần, after trả tăng dần; NextCursor là ID cuối trang dạng JSON string.</summary>
public sealed record CursorPagedResult<T>(IReadOnlyList<T> Items, [property:System.Text.Json.Serialization.JsonNumberHandling(System.Text.Json.Serialization.JsonNumberHandling.WriteAsString|System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString)] long? NextCursor, bool HasMore);
