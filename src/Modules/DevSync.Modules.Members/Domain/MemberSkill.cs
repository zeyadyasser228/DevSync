using DevSync.Shared.Kernel.Primitives;

namespace DevSync.Modules.Members.Domain;

public class MemberSkill : Entity
{
    public Guid MemberId { get; private set; }
    public string SkillName { get; private set; } = string.Empty;
    public int YearsOfExperience { get; private set; }
    public string SkillLevel { get; private set; } = "Intermediate"; // e.g., Beginner, Intermediate, Expert

    private MemberSkill()
    {
    }

    public static MemberSkill Create(
        Guid memberId,
        string skillName,
        int yearsOfExperience,
        string skillLevel)
    {
        return new MemberSkill
        {
            Id = Guid.NewGuid(),
            MemberId = memberId,
            SkillName = skillName.Trim().ToLowerInvariant(),
            YearsOfExperience = yearsOfExperience,
            SkillLevel = skillLevel.Trim()
        };
    }

    public void Update(int yearsOfExperience, string skillLevel)
    {
        YearsOfExperience = yearsOfExperience;
        SkillLevel = skillLevel.Trim();
    }
}
