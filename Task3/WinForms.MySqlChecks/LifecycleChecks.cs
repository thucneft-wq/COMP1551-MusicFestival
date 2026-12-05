// AI-assisted test-harness diagnostic. No MySQL access and no product changes.
using System.Text.Json;
using MusicFestival.Desktop;
using MusicFestival.Services;

namespace WinForms.MySqlChecks;

internal static class LifecycleChecks
{
    internal static void Run(string output)
    {
        string destination = Path.GetFullPath(output);
        Directory.CreateDirectory(destination);
        string path = Path.Combine(destination, "lifecycle-results.json");
        if (File.Exists(path)) { Environment.ExitCode = 3; return; }
        var checks = new List<object>();
        void Check(string name, bool passed)
        {
            checks.Add(new { name, passed });
            if (!passed) throw new InvalidOperationException(name);
        }
        ApplicationConfiguration.Initialize();
        var repository = new PracticeRepository();
        var controller = new DesktopController(new FestivalService(repository));
        using var main = new MainForm(controller, true);
        main.Shown += async (_, _) =>
        {
            string? failure = null;
            try
            {
                await main.Pending;
                // Reproduce the old helper's timing exactly, without SQL or real credentials.
                using (var early = new RecordForm(controller, repository.GetById(101), repository.GetGenres(), repository.GetCategories(), true))
                {
                    bool shown = false;
                    early.Shown += (_, _) => shown = true;
                    early.Confirm = (_, _) => false;
                    early.Show(main);
                    Check("Old helper returns before Shown", !shown);
                    early.Fields["Name"].Text = "Must not persist";
                    await early.SaveAsync();
                    early.Close();
                    Check("Old premature input reproduces unexpected close", early.IsDisposed);
                }
                // Exercise the same corrected helper used by the live suite.
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    using var form = await Program.Editor(main, controller, repository, repository.GetById(101));
                    int savePrompts = 0, discardPrompts = 0;
                    form.Confirm = (_, title) => { if (title == "Confirm save") savePrompts++; if (title == "Discard changes") discardPrompts++; return false; };
                    form.Fields["Name"].Text = "Must not persist";
                    await form.SaveAsync();
                    Check($"{attempt}: cancelled save requested confirmation", savePrompts == 1 && form.SavedId is null);
                    form.Close();
                    Check($"{attempt}: Keep editing requested confirmation and kept form open", discardPrompts == 1 && !form.IsDisposed && form.Visible);
                    form.Confirm = (_, _) => true;
                    form.Close();
                    Check($"{attempt}: discard closes without a repository write", form.IsDisposed && repository.Writes == 0 && repository.GetById(101)!.Name == "Alex Morgan");
                }
            }
            catch (Exception ex) { failure = ex.GetType().Name + ": " + ex.Message; Environment.ExitCode = 1; }
            finally
            {
                File.WriteAllText(path, JsonSerializer.Serialize(new { scope = "Offline lifecycle diagnostic only; no MySQL connection", checks, failure }, new JsonSerializerOptions { WriteIndented = true }));
                main.Close();
            }
        };
        Application.Run(main);
    }
}
