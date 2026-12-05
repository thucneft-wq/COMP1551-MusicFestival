// AI-assisted implementation: OpenAI ChatGPT, 22 October 2026. See README.md.
// BEGIN AI-GENERATED CODE QUOTATION "
// Explanatory comments added with OpenAI ChatGPT assistance, 26 October 2026.
using MusicFestival.Repositories;
using MusicFestival.Services;

namespace MusicFestival.Desktop;

internal static class Program
{
    // WinForms runs its message loop on a single-threaded apartment.
    // The attribute applies to this entry point, not to repository worker tasks.
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        // Test modes receive an output directory and return before normal startup.
        // Both harnesses select their own in-memory repository explicitly.
        // They must not be interpreted as a successful connection to MySQL.
        if (args.Length == 2 && args[0] == "--design-check")
        {
            BackstageChecks.Run(args[1]);
            return;
        }
        if (args.Length == 2 && args[0] == "--self-test")
        {
            DesktopChecks.Run(args[1]);
            return;
        }
        bool demo = args.Length == 1 && args[0] == "--demo";
        // Reject misspelled flags rather than unexpectedly starting database mode.
        // No arguments deliberately selects the normal MySQL-backed application.
        if (args.Length > 0 && !demo)
        {
            MessageBox.Show("Use no arguments for MySQL, or --demo for temporary in-memory practice.", "Festival Operations");
            return;
        }
        // Demo mode is explicit and never reads credentials or opens MySQL.
        // The normal path uses exactly the existing repository and service.
        IPersonRepository repository = demo ? new PracticeRepository() : new PersonRepository(DatabaseSettings.FromEnvironment);
        // Pass the environment-settings factory to the repository rather than a password.
        // Neither the window title nor the mode flag contains connection credentials.
        // Inject one repository through the service and desktop adapter.
        // This keeps the console's domain rules shared with the graphical view.
        // Application.Run owns the main window's lifetime and dispatches UI events.
        Application.Run(new MainForm(new DesktopController(new FestivalService(repository)), demo));
    }
}
// END AI-GENERATED CODE QUOTATION "
