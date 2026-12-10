using Content.Server.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS14.Admin.Helpers;

namespace SS14.Admin.Pages.EventItems;

[Authorize(Roles = EventItemsHelper.ManageRole)]
[ValidateAntiForgeryToken]
public sealed class Delete : PageModel
{
    private readonly PostgresServerDbContext _dbContext;

    public HorizonAdminLoadout Item { get; private set; } = default!;
    public Player? Player { get; private set; }

    public Delete(PostgresServerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var item = await _dbContext.HorizonAdminLoadout.SingleOrDefaultAsync(i => i.Id == id);
        if (item == null)
            return NotFound();

        Item = item;
        Player = await _dbContext.Player.SingleOrDefaultAsync(p => p.UserId == item.PlayerUserId);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var item = await _dbContext.HorizonAdminLoadout.SingleOrDefaultAsync(i => i.Id == id);
        if (item == null)
            return NotFound();

        _dbContext.HorizonAdminLoadout.Remove(item);
        await _dbContext.SaveChangesAsync();

        TempData.SetStatusInformation($"Deleted event item #{id} ({item.CustomName ?? item.PrototypeId})");
        return RedirectToPage("./Index");
    }
}
