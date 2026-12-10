using Content.Server.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS14.Admin.Helpers;

namespace SS14.Admin.Pages.EventItems;

[Authorize(Roles = EventItemsHelper.ManageRole)]
[ValidateAntiForgeryToken]
public sealed class Edit : PageModel
{
    private readonly PostgresServerDbContext _dbContext;

    [BindProperty] public EventItemInput Input { get; set; } = new();

    public HorizonAdminLoadout Item { get; private set; } = default!;
    public Player? Player { get; private set; }

    public Edit(PostgresServerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!await Load(id))
            return NotFound();

        Input = EventItemInput.FromEntity(Item);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!await Load(id))
            return NotFound();

        var error = Input.ApplyTo(Item, isNew: false);
        if (error != null)
        {
            TempData.SetStatusError(error);
            return Page();
        }

        await _dbContext.SaveChangesAsync();

        TempData["HighlightEventItem"] = Item.Id;
        TempData.SetStatusInformation($"Saved event item #{Item.Id}");
        return RedirectToPage("./Index", new { search = Item.PlayerUserId.ToString() });
    }

    private async Task<bool> Load(int id)
    {
        var item = await _dbContext.HorizonAdminLoadout.SingleOrDefaultAsync(i => i.Id == id);
        if (item == null)
            return false;

        Item = item;
        Player = await _dbContext.Player.SingleOrDefaultAsync(p => p.UserId == item.PlayerUserId);
        return true;
    }
}
