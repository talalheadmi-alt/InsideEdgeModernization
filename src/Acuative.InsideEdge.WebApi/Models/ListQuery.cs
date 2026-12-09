using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.SharedKernel.Paging;
using Microsoft.AspNetCore.Mvc;

namespace Acuative.InsideEdge.WebApi.Models;

public sealed class ListQuery
{
    private static readonly HashSet<string> ReservedNames =
        new(["page", "pageSize", "search", "sortBy", "desc", "activeOnly"], StringComparer.OrdinalIgnoreCase);

    [FromQuery(Name = "page"), Range(1, int.MaxValue)]
    public int? Page { get; set; }

    [FromQuery(Name = "pageSize"), Range(1, PageRequest.MaxPageSize)]
    public int? PageSize { get; set; }

    [FromQuery(Name = "search"), StringLength(PageRequest.MaxSearchLength)]
    public string? Search { get; set; }

    [FromQuery(Name = "sortBy"), StringLength(PageRequest.MaxSortByLength)]
    public string? SortBy { get; set; }

    [FromQuery(Name = "desc")]
    public bool? Desc { get; set; }

    [FromQuery(Name = "activeOnly")]
    public bool? ActiveOnly { get; set; }

    public PageRequest ToPageRequest(IQueryCollection query)
    {
        ArgumentNullException.ThrowIfNull(query);

        return new PageRequest
        {
            Page = Page ?? 1,
            PageSize = PageSize ?? PageRequest.DefaultPageSize,
            Search = Search,
            SortBy = SortBy,
            SortDescending = Desc ?? false,
            ActiveOnly = ActiveOnly ?? false,
            Filters = query
                .Where(parameter => !ReservedNames.Contains(parameter.Key))
                .ToDictionary(parameter => parameter.Key, parameter => parameter.Value.ToString(), StringComparer.OrdinalIgnoreCase)
        };
    }
}
