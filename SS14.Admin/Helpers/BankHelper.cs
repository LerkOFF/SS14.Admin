namespace SS14.Admin.Helpers;

/// <summary>
/// Helpers for editing character bank balances (profile.bank_balance).
/// </summary>
public static class BankHelper
{
    /// <summary>
    /// Admin flag required to change bank balances.
    /// </summary>
    public const string ManageRole = "DEBUG";

    public static string Format(int balance)
    {
        return balance.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ");
    }
}
