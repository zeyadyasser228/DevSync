using DevSync.Shared.Kernel.Primitives;
using DevSync.Modules.Members.Domain.Enums;

namespace DevSync.Modules.Members.Domain;

public class Member : AggregateRoot
{
    public Guid UserId { get; private set; }
    public Guid OrganizationId { get; private set; }
    public string? EmployeeNumber { get; private set; }
    public string JobTitle { get; private set; } = "Developer";
    public Guid? DepartmentId { get; private set; }
    public SeniorityLevel SeniorityLevel { get; private set; } = SeniorityLevel.Mid;
    public EmploymentType EmploymentType { get; private set; } = EmploymentType.FullTime;
    public WorkStatus WorkStatus { get; private set; } = WorkStatus.Onboarding;
    public DateTime? HireDate { get; private set; }
    public string? Bio { get; private set; }
    public string? AvatarUrl { get; private set; }
    public string TimeZone { get; private set; } = "UTC";
    public Guid? ManagerId { get; private set; }
    public Guid? TeamId { get; private set; }

    private readonly List<MemberSkill> _skills = new();
    public virtual IReadOnlyCollection<MemberSkill> Skills => _skills.AsReadOnly();

    private Member()
    {
    }

    public static Member CreateDefault(Guid membershipId, Guid userId, Guid organizationId)
    {
        return new Member
        {
            Id = membershipId,
            UserId = userId,
            OrganizationId = organizationId,
            JobTitle = "Developer",
            SeniorityLevel = SeniorityLevel.Mid,
            EmploymentType = EmploymentType.FullTime,
            WorkStatus = WorkStatus.Onboarding,
            HireDate = DateTime.UtcNow,
            TimeZone = "UTC"
        };
    }

    public void UpdateProfile(
        string jobTitle,
        SeniorityLevel seniorityLevel,
        EmploymentType employmentType,
        string? employeeNumber,
        string? bio,
        string? avatarUrl,
        string timeZone)
    {
        JobTitle = jobTitle.Trim();
        SeniorityLevel = seniorityLevel;
        EmploymentType = employmentType;
        EmployeeNumber = employeeNumber?.Trim();
        Bio = bio?.Trim();
        AvatarUrl = avatarUrl?.Trim();
        TimeZone = timeZone.Trim();
    }

    public void UpdateStatus(WorkStatus newStatus)
    {
        WorkStatus = newStatus;
    }

    public void Deactivate()
    {
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        WorkStatus = WorkStatus.Inactive;
    }

    public void AddOrUpdateSkill(string skillName, int yearsOfExperience, string skillLevel)
    {
        var normalizedSkill = skillName.Trim().ToLowerInvariant();
        var existingSkill = _skills.FirstOrDefault(s => s.SkillName == normalizedSkill);

        if (existingSkill != null)
        {
            existingSkill.Update(yearsOfExperience, skillLevel);
        }
        else
        {
            _skills.Add(MemberSkill.Create(Id, normalizedSkill, yearsOfExperience, skillLevel));
        }
    }

    public void ClearSkills()
    {
        _skills.Clear();
    }
}
