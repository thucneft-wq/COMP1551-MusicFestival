// AI attribution: OpenAI ChatGPT, 19-20 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Views;
using MusicFestival.Services;
using MusicFestival.Repositories;
using MusicFestival.Models;

namespace MusicFestival.Controllers;

/// <summary>
/// Coordinates the menu. The view handles all interactive input/output.
/// Coordinates confirmed add, edit and delete actions as well as record reads.
/// SQL and connection details never belong in this class.
/// </summary>
public sealed class FestivalController
{
    private readonly ConsoleView view;
    private readonly FestivalService service;

    // Dependencies are supplied by Program rather than hidden global state.
    // Checks can therefore exercise the real menu workflow with controlled input.
    public FestivalController(ConsoleView view, FestivalService service)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(service);
        this.view = view;
        this.service = service;
    }

    // One controller owns the menu lifecycle; individual actions return here.
    // ReadMenuChoice also maps exhausted input to Exit for redirected input tests.
    public void Run()
    {
        view.ShowMessage("TASK 3 STEP 7 - ADD / VIEW / EDIT / DELETE / SEARCH");
        view.ShowMessage("Add, edit and delete change MySQL only after confirmation.");

        // Re-display the menu after each action. Exit returns from Run itself.
        // There is no recursive Run() call, so repeated choices do not grow the stack.
        while (true)
        {
            int choice = view.ReadMenuChoice();
            switch (choice)
            {
                case 1: AddRecord(); break;
                case 2: ViewAll(); break;
                case 3: ViewByRole(); break;
                case 4: EditRecord(); break;
                case 5: DeleteRecord(); break;
                case 6: SearchRecords(); break;
                case 0:
                    view.ShowMessage("Goodbye.");
                    return;
            }
        }
    }

    // Gather a candidate, confirm it, then delegate validation and saving.
    // The controller coordinates; all SQL remains in the repository.
    public void AddRecord()
    {
        view.ShowMessage("\nADD RECORD");
        Role? role = view.ReadRole();
        if (!role.HasValue) return;
        try
        {
            // Load only the catalogue this role needs, using the service boundary.
            var genres = role == Role.Performer ? service.GetGenres() : Array.Empty<Genre>();
            var categories = role == Role.Vendor ? service.GetCategories() : Array.Empty<ProductCategory>();
            Person? candidate = view.ReadPerson(role.Value, genres, categories);
            // Null represents cancellation, not an incomplete object to persist.
            // All input is collected before any write transaction starts.
            if (candidate is null) { ShowAddCancelled(); return; }
            while (true)
            {
                if (!view.ConfirmAdd(candidate)) { ShowAddCancelled(); return; }
                try
                {
                    // The saved ID comes from MySQL; do not guess it from list size.
                    // Returning normally from Add means Commit was acknowledged.
                    int id = service.Add(candidate);
                    view.ShowMessage($"Record saved successfully. PersonID: {id}");
                    break;
                }
                catch (DuplicateEmailException error)
                {
                    // A rejected duplicate never reaches a successful Commit.
                    // Keep other fields; ask for a new email and confirmation again.
                    view.ShowMessage(error.Message);
                    string? email = view.ReadReplacementEmail();
                    if (email is null) { ShowAddCancelled(); return; }
                    // Only this unsaved candidate changes; no stored person is mutated.
                    // The next loop iteration shows the corrected preview before saving.
                    candidate.UpdateContact(candidate.Name, candidate.Telephone, email);
                }
            }
        }
        // Catalogue/email reads may fail before a write is attempted.
        // Keep that preparation failure distinct from an uncertain write outcome.
        catch (RecordReadException error) { view.ShowMessage("Unable to prepare Add. " + error.Message); }
        catch (RecordWriteException error) { view.ShowMessage("Add not confirmed. " + error.Message); }
        catch (ArgumentException error) { view.ShowMessage("Record rejected. " + error.Message); }
        view.WaitForReturn();
    }

    private void ShowAddCancelled() => view.ShowMessage("Add cancelled. No record was saved.");

    // Read-only workflow: no confirmation or write method is needed.
    // Cancellation returns immediately, leaving the next menu input untouched.
    public void SearchRecords()
    {
        string? term = view.ReadSearchTerm();
        if (term is null) return;
        try
        {
            view.ShowSearchResults(service.Search(term), term);
        }
        catch (RecordReadException error)
        {
            // Do not misreport an unavailable database as a successful empty search.
            view.ShowMessage("Unable to search records. " + error.Message);
        }
        view.WaitForReturn();
    }

    public void ViewAll()
    {
        try
        {
            // Fetch/validate the complete list before showing any records.
            view.ShowRecords(service.GetAll());
        }
        catch (RecordReadException error)
        {
            // Only safe, deliberate messages cross this boundary, never raw SQL errors.
            view.ShowMessage("Unable to display records. " + error.Message);
        }
        view.WaitForReturn();
    }
    // Role selection is shared with Add, but this path only requests a listing.
    // The service verifies the repository returned the requested role.
    public void ViewByRole()
    {
        Role? role = view.ReadRole();
        // Cancel/EOF returns without touching the database or pausing again.
        if (!role.HasValue) return;
        try
        {
            view.ShowRecords(service.GetByRole(role.Value), role.Value);
        }
        catch (RecordReadException error)
        {
            view.ShowMessage("Unable to display records. " + error.Message);
        }
        view.WaitForReturn();
    }
    // Both operations use the same ID lookup and error-handling boundary.
    // The flag selects the workflow; it never changes the selected person's role.
    public void EditRecord() => ChangeRecord(false);
    public void DeleteRecord() => ChangeRecord(true);

    private void ChangeRecord(bool delete)
    {
        view.ShowMessage(delete ? "\nDELETE RECORD" : "\nEDIT RECORD");
        int? id = view.ReadPersonId(delete ? "delete" : "edit");
        if (!id.HasValue) return;
        try
        {
            Person? original = service.GetById(id.Value);
            // A missing ID stops before a form or destructive confirmation appears.
            // This includes an ID that was deleted during an earlier menu action.
            if (original is null) throw new RecordNotFoundException();
            if (delete)
            {
                if (!view.ConfirmChange(original, true)) { ShowChangeCancelled(true); return; }
                // The preview has already identified the exact record to remove.
                // A database re-check still protects against a stale preview.
                service.Delete(original);
                view.ShowMessage($"Record deleted successfully. PersonID: {id.Value}");
            }
            else
            {
                // Reuse Add's parsing, but create a NEW candidate with the saved ID.
                // Cancel/invalid input cannot mutate the original displayed record.
                var genres = original is Performer ? service.GetGenres() : Array.Empty<Genre>();
                var categories = original is Vendor ? service.GetCategories() : Array.Empty<ProductCategory>();
                Person? candidate = view.ReadPerson(original.Role, genres, categories, original);
                if (candidate is null) { ShowChangeCancelled(false); return; }
                while (true)
                {
                    if (!view.ConfirmChange(candidate, false)) { ShowChangeCancelled(false); return; }
                    try
                    {
                        // Keep the original snapshot even when the email is retried.
                        // Replacing it would hide changes made by another writer.
                        service.Edit(original, candidate);
                        view.ShowMessage($"Changes saved successfully. PersonID: {id.Value}");
                        break;
                    }
                    catch (DuplicateEmailException error)
                    {
                        view.ShowMessage(error.Message);
                        string? email = view.ReadReplacementEmail();
                        if (email is null) { ShowChangeCancelled(false); return; }
                        candidate.UpdateContact(candidate.Name, candidate.Telephone, email);
                    }
                }
            }
        }
        // Not-found and conflict exceptions are expected write-boundary failures.
        // Their safe messages explain whether to re-enter an ID or reload a preview.
        catch (RecordReadException error) { view.ShowMessage("Unable to load record. " + error.Message); }
        catch (RecordWriteException error) { view.ShowMessage("Change not confirmed. " + error.Message); }
        catch (ArgumentException error) { view.ShowMessage("Record rejected. " + error.Message); }
        // Pause only after a completed attempt; cancellation branches return above.
        // The menu remains usable after expected validation or storage errors.
        view.WaitForReturn();
    }

    private void ShowChangeCancelled(bool delete) =>
        view.ShowMessage(delete ? "Deletion cancelled. No data changed." : "Edit cancelled. No data changed.");
}
// END AI-GENERATED CODE QUOTATION "
