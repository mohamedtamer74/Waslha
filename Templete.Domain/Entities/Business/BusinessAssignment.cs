using System.ComponentModel.DataAnnotations.Schema;

namespace Templete.Domain.Entities;

public class BusinessAssignment : EntityBase
{
    public int UserId { get; set; }

    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;

    public int BusinessId { get; set; }
    public Business Business { get; set; } = null!;
}
