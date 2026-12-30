using System.ComponentModel;
using Kalkulacie.App.Forms;
using Kalkulacie.App.Update;

namespace Kalkulacie.App;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += OnThreadException;

        ApplicationConfiguration.Initialize();
        UiZoom.Load(); // skôr než vznikne prvé okno — zväčšuje sa už úvodná obrazovka

        // Úvodná obrazovka čo najskôr — otvorenie DB (záloha, migrácie) a prvé okno chvíľu trvajú
        using var splash = new SplashForm();
        splash.ShowStatus("Spúšťam…");

        // Po aktualizácii počkať, kým skončí predchádzajúca verzia (drží otvorenú databázu)
        bool restartAfterUpdate = Updater.IsRestartAfterUpdate(args);
        if (restartAfterUpdate)
        {
            splash.ShowStatus("Dokončujem aktualizáciu…");
            Updater.WaitForPreviousInstance(args);
        }

#if DEBUG
        // Profil „Test“: vlastná databáza so vzorovými dátami namiesto výberu DB
        bool testData = args.Contains(TestData.Argument);
        if (testData) AppDb.PrepareDataDir();
        var dbPath = testData ? TestData.DbPath : ChooseDatabaseOnStartup(splash);
#else
        var dbPath = ChooseDatabaseOnStartup(splash);
#endif
        if (dbPath is null) return;

        splash.ShowStatus($"Otváram databázu {Path.GetFileNameWithoutExtension(dbPath)}…");
        AppDb.Open(dbPath);
#if DEBUG
        if (testData) TestData.SeedIfEmpty();
#endif

        // Materiály a réžie sú spoločné pre všetky databázy — ak sa líšia, ponúkne sa zosúladenie
        if (SharedCatalog.FindDifferences() is { } differences)
        {
            splash.Hide(); // pred zobrazením okna, z rovnakého dôvodu ako pri výbere databázy
            using var align = new CatalogAlignForm(differences);
            align.ShowDialog();
        }

        _afterStart = () =>
        {
            splash.Close();
            Updater.CleanupAfterSuccessfulStart(restartAfterUpdate);
        };
        using var context = new ApplicationContext();
        OpenMainForm(context, replaced: null);
        Application.Run(context);
    }

    /// <summary>
    /// Čo treba spraviť po zobrazení hlavného menu pri štarte (zavrieť úvodnú obrazovku). Spustí to prvé okno,
    /// ktoré sa naozaj zobrazí — hlavné menu, ktoré sa na obrazovku nezmestí, sa nahradí menším ešte predtým.
    /// </summary>
    private static Action? _afterStart;

    /// <summary>
    /// Otvorí hlavné menu. Po zmene zväčšenia sa postaví nanovo (okná sa stavajú pre aktuálne zväčšenie)
    /// a nahradí pôvodné — program pritom beží ďalej, lebo hlavným oknom je už nové.
    /// </summary>
    private static void OpenMainForm(ApplicationContext context, MainForm? replaced)
    {
        var form = new MainForm(replaced);
        form.Shown += (_, _) =>
        {
            var afterStart = _afterStart;
            _afterStart = null;
            afterStart?.Invoke();
        };
        form.ZoomChanged += (_, _) => OpenMainForm(context, form);
        context.MainForm = form;
        form.Show();
        replaced?.Close();
    }

    /// <summary>
    /// 0 databáz → vytvorí sa nová kalkulacie.db, 1 → použije sa, viac → výber v okne.
    /// Vráti null, ak používateľ výber zrušil.
    /// </summary>
    private static string? ChooseDatabaseOnStartup(SplashForm splash)
    {
        AppDb.PrepareDataDir();
        var databases = AppDb.ListDatabases();

        switch (databases.Count)
        {
            case 0:
                return Path.Combine(AppDb.DataDir, AppDb.DefaultDbFileName);
            case 1:
                return databases[0];
            default:
                using (var picker = new DatabasePickerForm())
                {
                    // Počas výberu úvodnú obrazovku schovať, aby neprekážala. Schovať ju treba PRED
                    // zobrazením výberu — inak by sa stala vlastníkom dialógu a jej schovanie by ho ovplyvnilo.
                    splash.Hide();
                    return picker.ShowDialog() == DialogResult.OK ? picker.SelectedPath : null;
                }
        }
    }

    private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
    {
        string message = e.Exception switch
        {
            Win32Exception { NativeErrorCode: 1722 } =>
                "Tlačiareň nie je dostupná.\n\nSkontrolujte:\n" +
                "• či je nainštalovaná tlačiareň\n" +
                "• ci bezi sluzba 'Print Spooler' (tlacovy front)",
            _ => $"Nastala neočakávaná chyba:\n{e.Exception.Message}"
        };

        MessageBox.Show(message, "Chyba", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
