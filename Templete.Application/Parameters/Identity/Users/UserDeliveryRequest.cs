namespace Template.Application.Dtos
{
    public class UserDeliveryRequest : UserRequest
    {
        public string? Phone2 { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public DeliveryEarningMethod DeliveryEarningMethod { get; set; }
        public decimal? DeliveryEarningPerOrder { get; set; }
        public string VehicleBrand { get; set; } = null!;
        public string VehicleModel { get; set; } = null!;
        public string VehiclePlateNumber { get; set; } = null!;
        public List<int> AreaIds { get; set; } = [];
    }
}
