using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.SharedKernel.Paging;

public sealed record PageRequest
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 500;
    public const int MaxSearchLength = 200;
    public const int MaxSortByLength = 100;

    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; init; } = DefaultPageSize;

    [StringLength(MaxSearchLength)]
    public string? Search { get; init; }

    [StringLength(MaxSortByLength)]
    public string? SortBy { get; init; }

    public bool SortDescending { get; init; }

    public bool ActiveOnly { get; init; }

    public IReadOnlyDictionary<string, string> Filters { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public PageRequest Normalize() => this with
    {
        Page = Math.Max(1, Page),
        PageSize = Math.Clamp(PageSize, 1, MaxPageSize),
        Search = string.IsNullOrWhiteSpace(Search) ? null : Search.Trim(),
        SortBy = string.IsNullOrWhiteSpace(SortBy) ? null : SortBy.Trim()
    };

    public int Skip => (Math.Max(1, Page) - 1) * Math.Clamp(PageSize, 1, MaxPageSize);
}
