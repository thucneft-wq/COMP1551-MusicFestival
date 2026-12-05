// AI attribution: OpenAI ChatGPT, 18 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
namespace MusicFestival.Models;

/// <summary>
/// An immutable catalogue item that several vendors may select.
/// CategoryId identifies the category; Name is its display label.
/// A vendor-category relationship is represented by the vendor's list.
/// </summary>
public sealed class ProductCategory
{
    public int CategoryId { get; }
    public string Name { get; }

    // The name can be displayed without making database access part of the model.
    // A positive ID alone does not prove the category currently exists in MySQL.
    public ProductCategory(int categoryId, string name)
    {
        if (categoryId <= 0)
            throw new ArgumentOutOfRangeException(nameof(categoryId), "Use an existing positive category ID.");
        CategoryId = categoryId;
        Name = DomainValidation.RequiredText(name, 80, nameof(name));
    }
}
// END AI-GENERATED CODE QUOTATION "
