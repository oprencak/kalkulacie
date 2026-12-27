using System.Globalization;

namespace Kalkulacie.App;

/// <summary>
/// Zväčšenie celého rozhrania (písmo aj rozloženie okien). Nastavuje sa v hlavnom menu a pamätá sa
/// v súbore <c>data\zvacsenie.txt</c> — vedľa databáz, takže platí pre túto kópiu programu na tomto počítači
/// bez ohľadu na to, ktorá databáza je otvorená. Na okná ho aplikuje <see cref="Forms.AppForm"/>.
/// </summary>
public static class UiZoom
{
    private const string FileName = "zvacsenie.txt";

    /// <summary>Ponúkané stupne v percentách.</summary>
    public static IReadOnlyList<int> Levels { get; } = [100, 110, 125, 150, 175, 200];

    public static int Percent { get; private set; } = 100;

    public static float Factor => Percent / 100f;

    /// <summary>Rozmer v bodoch obrazovky zadaný pre 100 % prepočíta na aktuálne zväčšenie.</summary>
    public static int Px(int value) => (int)Math.Round(value * Factor);

    /// <summary>Načíta uložené zväčšenie; bez súboru alebo pri chybe ostáva 100 %.</summary>
    public static void Load()
    {
        try
        {
            var file = Path.Combine(AppDb.DataDir, FileName);
            if (File.Exists(file) &&
                int.TryParse(File.ReadAllText(file).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int percent))
            {
                Percent = Nearest(percent);
            }
        }
        catch
        {
            // Zväčšenie nie je kritické — program sa spustí pri 100 %
        }
    }

    /// <summary>Nastaví a zapamätá zväčšenie. Už otvorené okná sa nemenia — prejaví sa v novootvorených.</summary>
    public static void Set(int percent)
    {
        Percent = Nearest(percent);
        try
        {
            Directory.CreateDirectory(AppDb.DataDir);
            File.WriteAllText(Path.Combine(AppDb.DataDir, FileName), Percent.ToString(CultureInfo.InvariantCulture));
        }
        catch
        {
            // Zapamätanie nie je kritické — zväčšenie platí aspoň do zatvorenia programu
        }
    }

    /// <summary>Najbližší ponúkaný stupeň (súbor môže niekto upraviť ručne).</summary>
    private static int Nearest(int percent) => Levels.MinBy(level => Math.Abs(level - percent));
}
