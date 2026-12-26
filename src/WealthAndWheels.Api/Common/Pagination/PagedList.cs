namespace WealthAndWheels.Api.Common.Pagination;

public sealed record PagedList<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
