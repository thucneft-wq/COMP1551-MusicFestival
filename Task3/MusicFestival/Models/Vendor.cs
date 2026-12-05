// AI attribution: OpenAI ChatGPT, 18 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
namespace MusicFestival.Models;

/// <summary>
/// A Person representing a vendor contact and their business details.
/// Inherited Name is the contact person's name, not the stall name.
/// BusinessName is the separate vendor-specific name.
/// </summary>
public sealed class Vendor : Person
{
    private string businessName = string.Empty;
    private List<ProductCategory> categories = new();

    public string BusinessName => businessName;
    // Return protected access, never the writable internal list itself.
    public IReadOnlyList<ProductCategory> Categories => categories.AsReadOnly();
    public override Role Role => Role.Vendor;

    // Shared constructor arguments go to Person; the remaining ones stay here.
    public Vendor(string name, string telephone, string email, string businessName,
        IEnumerable<ProductCategory> categories, int personId = 0)
        : base(personId, name, telephone, email)
    {
        UpdateDetails(businessName, categories);
    }

    /// <summary>
    /// Replaces the business name and three distinct selected categories.
    /// The count follows the same lecturer-pending baseline as the SQL seed.
    /// This method neither creates catalogue entries nor writes link tables.
    /// </summary>
    public void UpdateDetails(string businessName, IEnumerable<ProductCategory> categories)
    {
        string validBusinessName = DomainValidation.RequiredText(businessName, 200, nameof(businessName));
        ArgumentNullException.ThrowIfNull(categories);
        // Defensive copy separates our state from the caller's list.
        // Catalogue objects are immutable, so copying the collection is sufficient.
        // No deep clone or SQL write is required for this in-memory replacement.
        List<ProductCategory> copy = categories.ToList();

        if (copy.Any(category => category is null))
            throw new ArgumentException("Categories must not contain null items.", nameof(categories));
        // Count distinct IDs: different object references can mean one category.
        if (copy.Count != 3 || copy.Select(category => category.CategoryId).Distinct().Count() != 3)
            throw new ArgumentException("A vendor requires exactly three distinct categories.", nameof(categories));

        // A category failure must not leave the business name partly changed.
        this.businessName = validBusinessName;
        this.categories = copy;
    }

    // The same virtual call used for a Performer returns vendor details here.
    public override string GetRoleDetails()
    {
        // Display descriptive names while persistence uses category IDs.
        // A person's contact name remains available through the inherited Name.
        string categoryNames = string.Join(", ", categories.Select(category => category.Name));
        return $"Business: {businessName}; Categories: {categoryNames}";
    }
}
// END AI-GENERATED CODE QUOTATION "
