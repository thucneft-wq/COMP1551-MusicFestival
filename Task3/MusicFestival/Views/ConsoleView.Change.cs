// AI attribution: OpenAI ChatGPT, 20 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Models;

namespace MusicFestival.Views;

public sealed partial class ConsoleView
{
    // Zero is a navigation command here, never a saved person's identity.
    // Parsing only establishes a valid positive ID; existence requires the service.
    // EOF and /cancel share the nullable return contract used by role selection.
    public int? ReadPersonId(string action)
    {
        try
        {
            return ReadValue<int?>($"PersonID to {action} (0 or /cancel to go back): ", text =>
            {
                if (!int.TryParse(text, out int id) || id < 0)
                    throw new ArgumentException("Enter a positive whole-number PersonID, or 0 to go back.");
                return id == 0 ? null : id;
            });
        }
        catch (InputCancelledException) { return null; }
    }

    // Show identity and details together so a destructive choice is unambiguous.
    // For Edit, person is the replacement; for Delete, it is the loaded original.
    // A true return authorizes an attempt, not a claim that MySQL has changed.
    public bool ConfirmChange(Person person, bool delete)
    {
        output.WriteLine(delete ? "\nDELETE RECORD - CHECK THE EXACT PERSON" : "\nEDIT PREVIEW - NOT SAVED");
        output.WriteLine($"PersonID: {person.PersonId} | {person.Name} | {person.Role}");
        output.WriteLine($"Telephone: {person.Telephone}; Email: {person.Email}");
        output.WriteLine(person.GetRoleDetails());
        if (delete)
            output.WriteLine("This permanently removes this person's record and its links. There is no Undo in this application.");
        try
        {
            // Empty input, N, /cancel and EOF are all safe defaults.
            return ReadValue(delete ? "Delete this record? Y/N (Enter = N): " : "Save these changes? Y/N (Enter = N): ",
                text => text.Trim().ToUpperInvariant() switch
                {
                    "Y" => true,
                    "N" or "" => false,
                    _ => throw new ArgumentException("Enter Y to confirm or N to cancel.")
                });
        }
        catch (InputCancelledException) { return false; }
    }
}
// END AI-GENERATED CODE QUOTATION "
