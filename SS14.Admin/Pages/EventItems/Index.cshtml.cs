using Content.Server.Database;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SS14.Admin.Helpers;
using EventItemJoin = SS14.Admin.Helpers.EventItemsHelper.EventItemJoin;

namespace SS14.Admin.Pages.EventItems;

public sealed class Index : PageModel
{
    private readonly PostgresServerDbContext _dbContext;

    public ISortState SortState { get; private set; } = default!;
    public PaginationState<EventItemJoin> Pagination { get; } = new(100);
    public Dictionary<string, string?> AllRouteData { get; } = new();

    public string? CurrentFilter { get; set; }
    public string Show { get; set; } = "all";

    public Index(PostgresServerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task OnGetAsync(
        string? sort,
        string? search,
        string? show,
        int? pageIndex,
        int? perPage)
    {
        Pagination.Init(pageIndex, perPage, AllRouteData);

        var items = EventItemsHelper.MakeEventItemJoin(_dbContext);
        items = SearchHelper.SearchEventItems(items, search);

        Show = show is "active" or "inactive" ? show : "all";
        items = Show switch
        {
            "active" => items.Where(i => i.Item.IsEnabled && (i.Item.RemainingUses == null || i.Item.RemainingUses > 0)),
            "inactive" => items.Where(i => !i.Item.IsEnabled || i.Item.RemainingUses <= 0),
            _ => items,
        };

        CurrentFilter = search;

        AllRouteData.Add("search", CurrentFilter);
        AllRouteData.Add("show", Show == "all" ? null : Show);

        var sortState = Helpers.SortState.Build(items);
        sortState.AddColumn("granted", i => i.Item.GrantedAt, SortOrder.Descending);
        sortState.AddColumn("name", i => i.Player!.LastSeenUserName);
        sortState.AddColumn("proto", i => i.Item.PrototypeId);
        sortState.AddColumn("cost", i => i.Item.CreditCost);
        sortState.Init(sort, AllRouteData);

        SortState = sortState;

        items = sortState.ApplyToQuery(items);

        await Pagination.LoadAsync(items);
    }
}
