
namespace Templete.Domain.Entities;

public class DeliveryAreaAssignment : EntityBase
{
    public int DeliveryId { get; set; }
    public User Delivery { get; set; } = null!;

    public int AreaId { get; set; }
    public Area Area { get; set; } = null!;
}
