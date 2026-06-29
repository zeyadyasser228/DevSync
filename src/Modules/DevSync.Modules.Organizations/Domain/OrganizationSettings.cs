using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Modules.Organizations.Domain;

public class OrganizationSettings : Entity
{
    public Guid OrganizationId { get; private set; }
    public string TimeZone { get; private set; } = "UTC";
    public string DefaultLanguage { get; private set; } = "en";
    public string? LogoUrl { get; private set; }
    public string Theme { get; private set; } = "Dark";
    public string DateFormat { get; private set; } = "yyyy-MM-dd";
    public string WorkingDays { get; private set; } = "Monday,Tuesday,Wednesday,Thursday,Friday";
    public string WorkingHours { get; private set; } = "09:00-17:00";

    private OrganizationSettings()
    {
    }

    public static OrganizationSettings CreateDefault(Guid organizationId)
    {
        return new OrganizationSettings
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId
        };
    }

    public void UpdateSettings(
        string timeZone,
        string defaultLanguage,
        string? logoUrl,
        string theme,
        string dateFormat,
        string workingDays,
        string workingHours)
    {
        TimeZone = timeZone.Trim();
        DefaultLanguage = defaultLanguage.Trim();
        LogoUrl = logoUrl?.Trim();
        Theme = theme.Trim();
        DateFormat = dateFormat.Trim();
        WorkingDays = workingDays.Trim();
        WorkingHours = workingHours.Trim();
    }
}
