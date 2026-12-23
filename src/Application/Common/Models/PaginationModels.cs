using System.Text.Json.Serialization;

namespace CarStop.Application.Common.Models;

/// <summary>
/// Standard legacy pagination envelope: { data, page, limit, total, totalPages }.
/// </summary>
public sealed record PagedResponse<T>(
    [property: JsonPropertyName("data")] IReadOnlyList<T> Data,
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("limit")] int Limit,
    [property: JsonPropertyName("total")] int Total,
    [property: JsonPropertyName("totalPages")] int TotalPages)
{
    public static PagedResponse<T> Create(IReadOnlyList<T> data, int page, int limit, int total)
    {
        var safeLimit = limit <= 0 ? 1 : limit;
        var safePage = page <= 0 ? 1 : page;
        var safeTotal = Math.Max(0, total);
        var totalPages = safeTotal == 0 ? 0 : (int)Math.Ceiling((double)safeTotal / safeLimit);
        return new PagedResponse<T>(data, safePage, safeLimit, safeTotal, totalPages);
    }
}

public sealed record RecordsPaginationMeta(
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("pageSize")] int PageSize,
    [property: JsonPropertyName("total")] int Total,
    [property: JsonPropertyName("totalPages")] int TotalPages);

/// <summary>
/// Legacy /recordsParking pagination envelope: { data, pagination: { page, pageSize, total, totalPages } }.
/// </summary>
public sealed record RecordsPagedResponse<T>(
    [property: JsonPropertyName("data")] IReadOnlyList<T> Data,
    [property: JsonPropertyName("pagination")] RecordsPaginationMeta Pagination)
{
    public static RecordsPagedResponse<T> Create(IReadOnlyList<T> data, int page, int pageSize, int total)
    {
        var safePageSize = pageSize <= 0 ? 1 : pageSize;
        var safePage = page <= 0 ? 1 : page;
        var safeTotal = Math.Max(0, total);
        var totalPages = safeTotal == 0 ? 0 : (int)Math.Ceiling((double)safeTotal / safePageSize);
        return new RecordsPagedResponse<T>(
            data,
            new RecordsPaginationMeta(safePage, safePageSize, safeTotal, totalPages));
    }
}

/// <summary>
/// Standard legacy error response contract: { "message": "string" }.
/// </summary>
public sealed record ErrorMessageResponse(
    [property: JsonPropertyName("message")] string Message);
