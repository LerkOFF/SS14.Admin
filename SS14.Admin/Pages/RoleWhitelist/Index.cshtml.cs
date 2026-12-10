using Content.Server.Database;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS14.Admin.Helpers;
using RoleWhitelistJoin = SS14.Admin.Helpers.RoleWhitelistHelper.RoleWhitelistJoin;

namespace SS14.Admin.Pages.RoleWhitelist;

public sealed class Index : PageModel
{
    private readonly PostgresServerDbContext _dbContext;

    public ISortState SortState { get; private set; } = default!;
    public PaginationState<RoleWhitelistJoin> Pagination { get; } = new(100);
    public Dictionary<string, string?> AllRouteData { get; } = new();

    public string? CurrentFilter { get; set; }
    public string? CurrentRole { get; set; }

    /// <summary>
    /// All role IDs that currently have at least one whitelist entry, with entry counts.
    /// </summary>
    public List<(string RoleId, int Count)> Roles { get; private set; } = new();

    public Index(PostgresServerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task OnGetAsync(
        string? sort,
        string? search,
        string? role,
        int? pageIndex,
        int? perPage)
    {
        Pagination.Init(pageIndex, perPage, AllRouteData);

        var roles = await _dbContext.RoleWhitelists
            .GroupBy(w => w.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .OrderBy(g => g.RoleId)
            .ToListAsync();
        Roles = roles.Select(r => (r.RoleId, r.Count)).ToList();

        var whitelist = RoleWhitelistHelper.MakeRoleWhitelistJoin(_dbContext);
        whitelist = SearchHelper.SearchRoleWhitelist(whitelist, search);

        if (!string.IsNullOrWhiteSpace(role))
        {
            var roleTrimmed = role.Trim();
            whitelist = whitelist.Where(w => w.RoleWhitelist.RoleId == roleTrimmed);
        }

        CurrentFilter = search;
        CurrentRole = role;

        AllRouteData.Add("search", CurrentFilter);
        AllRouteData.Add("role", CurrentRole);

        var sortState = Helpers.SortState.Build(whitelist);
        sortState.AddColumn("name", p => p.Player!.LastSeenUserName, SortOrder.Ascending);
        sortState.AddColumn("uid", p => p.RoleWhitelist.PlayerUserId);
        sortState.AddColumn("role", p => p.RoleWhitelist.RoleId);
        sortState.Init(sort, AllRouteData);

        SortState = sortState;

        whitelist = sortState.ApplyToQuery(whitelist);

        await Pagination.LoadAsync(whitelist);
    }
}
