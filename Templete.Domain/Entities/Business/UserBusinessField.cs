namespace Templete.Domain.Entities;

public class UserBusinessField : EntityBase
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int BusinessFieldId { get; set; }
    public BusinessField BusinessField { get; set; } = null!;
}
