using Content.Server.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS14.Admin.Helpers;

namespace SS14.Admin.Pages.Characters;

[Authorize(Roles = BankHelper.ManageRole)]
[ValidateAntiForgeryToken]
public sealed class EditBalance : PageModel
{
    private readonly PostgresServerDbContext _dbContext;
    private readonly ILogger<EditBalance> _logger;

    public Profile Profile { get; private set; } = default!;
    public Player? Player { get; private set; }

    [BindProperty] public InputModel Input { get; set; } = new();

    public sealed class InputModel
    {
        /// <summary>"set", "add" or "subtract".</summary>
        public string Mode { get; set; } = "add";
        public int Amount { get; set; }
        public string? Reason { get; set; }

        /// <summary>Balance the admin saw when opening the form, used to detect concurrent changes.</summary>
        public int ExpectedBalance { get; set; }

        public string? ReturnTo { get; set; }
    }

    public EditBalance(PostgresServerDbContext dbContext, ILogger<EditBalance> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<IActionResult> OnGetAsync(int id, string? returnTo)
    {
        if (!await Load(id))
            return NotFound();

        Input.ExpectedBalance = Profile.BankBalance;
        Input.ReturnTo = returnTo;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!await Load(id))
            return NotFound();

        if (Input.Amount < 0)
        {
            TempData.SetStatusError("Amount cannot be negative");
            return Page();
        }

        var oldBalance = Input.ExpectedBalance;
        long newBalanceLong = Input.Mode switch
        {
            "set" => Input.Amount,
            "add" => (long) oldBalance + Input.Amount,
            "subtract" => (long) oldBalance - Input.Amount,
            _ => -1,
        };

        if (Input.Mode is not ("set" or "add" or "subtract"))
        {
            TempData.SetStatusError("Unknown operation");
            return Page();
        }

        if (newBalanceLong < 0)
        {
            TempData.SetStatusError($"Balance cannot go below zero (current {BankHelper.Format(oldBalance)})");
            return Page();
        }

        if (newBalanceLong > int.MaxValue)
        {
            TempData.SetStatusError("Balance is too large");
            return Page();
        }

        var newBalance = (int) newBalanceLong;

        // Only update if nobody (the game or another admin) changed the balance since the form was opened.
        var updated = await _dbContext.Profile
            .Where(p => p.Id == id && p.BankBalance == oldBalance)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.BankBalance, newBalance));

        if (updated == 0)
        {
            Input.ExpectedBalance = Profile.BankBalance;
            TempData.SetStatusError(
                $"Balance was changed while you were editing (now {BankHelper.Format(Profile.BankBalance)}). Check and submit again.");
            return Page();
        }

        var admin = User.FindFirst("name")?.Value ?? "unknown";
        _logger.LogInformation(
            "Admin {Admin} changed bank balance of profile {ProfileId} ({CharacterName}, player {UserId}): {Old} -> {New} ({Mode} {Amount}). Reason: {Reason}",
            admin, id, Profile.CharacterName, Profile.Preference.UserId, oldBalance, newBalance, Input.Mode, Input.Amount,
            string.IsNullOrWhiteSpace(Input.Reason) ? "-" : Input.Reason.Trim());

        TempData.SetStatusInformation(
            $"{Profile.CharacterName}: balance {BankHelper.Format(oldBalance)} → {BankHelper.Format(newBalance)}");

        if (Input.ReturnTo == "player")
            return RedirectToPage("/Players/Info", new { userId = Profile.Preference.UserId });

        return RedirectToPage("./EditBalance", new { id });
    }

    private async Task<bool> Load(int id)
    {
        var profile = await _dbContext.Profile
            .Include(p => p.Preference)
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.Id == id);

        if (profile == null)
            return false;

        Profile = profile;
        Player = await _dbContext.Player.SingleOrDefaultAsync(p => p.UserId == profile.Preference.UserId);
        return true;
    }
}
