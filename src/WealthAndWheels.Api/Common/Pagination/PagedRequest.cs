using System.Text.Json.Serialization;

namespace WealthAndWheels.Api.Common.Pagination;

/// <summary>Query string of a list endpoint. Bind it with <c>[AsParameters]</c>.</summary>
public sealed record PagedRequest(
    int Page = 1, int PageSize = 10, string? SortBy = null, SortDirection SortDirection = SortDirection.Asc);

[JsonConverter(typeof(JsonStringEnumConverter<SortDirection>))]
public enum SortDirection
{
    Asc,
    Desc,
}
