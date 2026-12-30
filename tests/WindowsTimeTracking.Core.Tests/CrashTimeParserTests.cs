using WindowsTimeTracking.Core;

namespace WindowsTimeTracking.Core.Tests;

public class CrashTimeParserTests
{
    [Theory]
    [InlineData("Der vorherige Systemshutdown am 20.12.2026 um 22:15:30 war unerwartet.", 2026, 12, 20, 22, 15, 30)]
    [InlineData("The previous system shutdown at 11:15:30 PM on 12/20/2026 was unexpected.", 2026, 12, 20, 23, 15, 30)]
    [InlineData("The previous system shutdown at 7:15:30 AM on 12/20/2026 was unexpected.", 2026, 12, 20, 7, 15, 30)]
    public void LiestAbsturzzeitAusDerMeldung(string message, int y, int m, int d, int h, int min, int s)
    {
        var result = CrashTimeParser.Parse(message);

        Assert.NotNull(result);
        Assert.Equal(new DateTime(y, m, d, h, min, s), result.Value);
    }

    [Fact]
    public void MeldungOhneDatum_LiefertNull()
    {
        Assert.Null(CrashTimeParser.Parse("Der vorherige Systemshutdown war unerwartet."));
    }

    [Fact]
    public void LeereMeldung_LiefertNull()
    {
        Assert.Null(CrashTimeParser.Parse(null));
        Assert.Null(CrashTimeParser.Parse("   "));
    }
}
