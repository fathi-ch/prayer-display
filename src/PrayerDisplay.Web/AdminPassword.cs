using System.Security.Cryptography;
using System.Text;

namespace PrayerDisplay.Web;

// Single password guarding every change: the admin page and the display's Edit button.
// Read from the "AdminPassword" config key at startup (appsettings.json or env AdminPassword).
// ponytail: plain-text secret, brute force only slowed by a 1s delay per failed try;
// store a hash instead if the admin page is ever reachable outside the mosque LAN.
public static class AdminPassword
{
    private static byte[] _expected = [];

    public static void Configure(string? password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("AdminPassword is not set in configuration.");
        _expected = Encoding.UTF8.GetBytes(password);
    }

    public static bool Matches(string? input) =>
        _expected.Length > 0 &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(input ?? string.Empty), _expected);
}
