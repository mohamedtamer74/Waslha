namespace Templete.Application.Parameters;

public class AreaRequestDto
{
    public string Name { get; set; } = null!;
    public int CityId { get; set; }
    public decimal DeliveryPrice { get; set; }
}
