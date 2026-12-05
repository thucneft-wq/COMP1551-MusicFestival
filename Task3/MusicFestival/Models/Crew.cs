// AI attribution: OpenAI ChatGPT, 18 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
namespace MusicFestival.Models;

/// <summary>
/// A Person with an hourly rate, employment type and weekly hours.
/// FullTime and PartTime are enum values, not separate subclasses.
/// The hours rule depends on employment type, so they are updated together.
/// </summary>
public sealed class Crew : Person
{
    private decimal hourlyRate;
    private EmploymentType employmentType;
    private int weeklyHours;

    // No public setters: callers cannot bypass the related-field checks.
    public decimal HourlyRate => hourlyRate;
    public EmploymentType EmploymentType => employmentType;
    public int WeeklyHours => weeklyHours;
    public override Role Role => Role.Crew;

    // base(...) initializes the shared Person fields first.
    // UpdateDetails then checks this concrete role's starting values.
    public Crew(string name, string telephone, string email, decimal hourlyRate,
        EmploymentType employmentType, int weeklyHours, int personId = 0)
        : base(personId, name, telephone, email)
    {
        UpdateDetails(hourlyRate, employmentType, weeklyHours);
    }

    /// <summary>
    /// Updates all crew-specific fields, or changes none if validation fails.
    /// ConsoleView parses text into decimal/int before constructing the candidate.
    /// For example, abc is a parsing error; FullTime 24 is a rule violation.
    /// </summary>
    public void UpdateDetails(decimal hourlyRate, EmploymentType employmentType, int weeklyHours)
    {
        DomainValidation.Money(hourlyRate, nameof(hourlyRate));
        // A numeric cast can create an undefined enum value, so check it.
        if (!Enum.IsDefined(employmentType))
            throw new ArgumentException("Choose FullTime or PartTime.", nameof(employmentType));

        // Both ranges include their endpoints: 25/40 and 1/24.
        // Employment and hours form one invariant, so changing either requires
        // checking the proposed pair rather than the object's old employment type.
        bool validHours = employmentType == EmploymentType.FullTime
            ? weeklyHours >= 25 && weeklyHours <= 40
            : weeklyHours >= 1 && weeklyHours <= 24;
        if (!validHours)
            throw new ArgumentOutOfRangeException(nameof(weeklyHours),
                "FullTime requires 25-40 hours; PartTime requires 1-24 hours.");

        // Assign only after every check passes, including the hours rule.
        // FullTime-to-PartTime changes can propose a valid new pair in one call.
        // A rejected pair leaves the previous rate, type and hours intact.
        this.hourlyRate = hourlyRate;
        this.employmentType = employmentType;
        this.weeklyHours = weeklyHours;
    }

    // No cost-of-festival calculation is inferred from weekly hours.
    // This summary only reports the values stored in the current object.
    public override string GetRoleDetails()
    {
        return FormattableString.Invariant(
            $"Hourly rate: {hourlyRate:F2}; Employment: {employmentType}; Weekly hours: {weeklyHours}");
    }
}
// END AI-GENERATED CODE QUOTATION "
