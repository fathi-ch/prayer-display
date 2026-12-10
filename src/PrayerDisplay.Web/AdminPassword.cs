using System.Security.Cryptography;
using System.Text;

namespace PrayerDisplay.Web;

// Single password guarding every change: the admin page and the display's Edit button.
// ponytail: hardcoded by request, brute force only slowed by a 1s delay per failed try;
// move to configuration as a hashed secret if the admin page is ever reachable outside the mosque LAN.
public static class AdminPassword
{
    private static readonly byte[] Expected = Encoding.UTF8.GetBytes("imam");

    public static bool Matches(string? input) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(input ?? string.Empty), Expected);
}
