using Content.Server.Database;

namespace SS14.Admin.Helpers;

/// <summary>
/// Helper functions for working with Horizon admin-granted loadout items ("event items").
/// </summary>
/// <seealso cref="HorizonAdminLoadout"/>
public static class EventItemsHelper
{
    /// <summary>
    /// Flag required (same as in-game GrantEventItemEui) to create, edit or delete event items.
    /// </summary>
    public const string ManageRole = "DEBUG";

    /// <summary>
    /// Make a query that joins the horizon_admin_loadout table with the player table,
    /// if the player is known in the database.
    /// </summary>
    public static IQueryable<EventItemJoin> MakeEventItemJoin(PostgresServerDbContext dbContext)
    {
        var player = dbContext.Player;
        var items = dbContext.HorizonAdminLoadout;

        return items.LeftJoin(
            player,
            i => i.PlayerUserId,
            p => p.UserId,
            (i, p) => new EventItemJoin { Item = i, Player = p });
    }

    /// <summary>
    /// Whether the item will still be spawned for the player (same filter as EventItemsSpawnSystem).
    /// </summary>
    public static bool IsActive(HorizonAdminLoadout item)
    {
        return item.IsEnabled && (item.RemainingUses == null || item.RemainingUses > 0);
    }

    public sealed class EventItemJoin
    {
        public required HorizonAdminLoadout Item { get; set; }
        public Player? Player { get; set; }

        public void Deconstruct(out HorizonAdminLoadout item, out Player? player)
        {
            item = Item;
            player = Player;
        }
    }
}
