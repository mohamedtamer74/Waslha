namespace Template.Application.Dtos
{
    public class EmployeeDto : BaseUserDto
    {
        public int? MerchantId { get; set; }
        public string? MerchantName { get; set; }
        public List<BusinessAssignmentDto> BusinessAssignments { get; set; } = [];
    }
}
