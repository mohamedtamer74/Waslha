namespace Template.Application.Dtos
{
    public class DeliveryDto : BaseUserDto
    {
        public string? Phone2 { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public DeliveryEarningMethod? DeliveryEarningMethod { get; set; }
        public decimal? DeliveryEarningPerOrder { get; set; }
    }

    public class DeliveryDetailsDto : DeliveryDto
    {
        public string? VehicleBrand { get; set; }
        public string? VehicleModel { get; set; }
        public string? VehiclePlateNumber { get; set; }
        public List<int> AreaIds { get; set; } = [];
    }
}
