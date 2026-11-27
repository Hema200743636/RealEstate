using Microsoft.EntityFrameworkCore;

namespace Makany.Web.ViewModels.Common;

/// <summary>Simple paging wrapper used by every list screen (FR-17).</summary>
public class PagedList<T> : List<T>
{
    public int Page { get; }
    public int PageSize { get; }
    public int TotalCount { get; }
    public int TotalPages => PageSize <= 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
    public int FirstItemNumber => TotalCount == 0 ? 0 : ((Page - 1) * PageSize) + 1;
    public int LastItemNumber => Math.Min(Page * PageSize, TotalCount);

    public PagedList(IEnumerable<T> items, int totalCount, int page, int pageSize) : base(items)
    {
        TotalCount = totalCount;
        Page = page;
        PageSize = pageSize;
    }

    public static async Task<PagedList<T>> CreateAsync(IQueryable<T> source, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var total = await source.CountAsync(ct);
        var items = await source.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedList<T>(items, total, page, pageSize);
    }

    public static PagedList<T> Create(IEnumerable<T> source, int page, int pageSize)
    {
        var list = source.ToList();
        page = Math.Max(1, page);
        return new PagedList<T>(list.Skip((page - 1) * pageSize).Take(pageSize), list.Count, page, pageSize);
    }
}

public class ServiceResult
{
    public bool Succeeded { get; init; }
    public string? Error { get; init; }
    public static ServiceResult Ok() => new() { Succeeded = true };
    public static ServiceResult Fail(string error) => new() { Succeeded = false, Error = error };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Value { get; init; }
    public static ServiceResult<T> Ok(T value) => new() { Succeeded = true, Value = value };
    public static new ServiceResult<T> Fail(string error) => new() { Succeeded = false, Error = error };
}
