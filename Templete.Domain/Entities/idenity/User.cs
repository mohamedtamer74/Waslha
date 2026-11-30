
using Template.Domain.Entities;

namespace Templete.Domain.Entities
{
    /// <summary>
    /// حساب المستخدم، ويضم إعدادات الأدوار الحالية والعلاقات المرتبطة بها.
    /// </summary>
    public class User : IdentityUser<int>
    {
        public string Name { get; set; } = null!;
        public override string? Email { get => base.Email; set => base.Email = value; }
        public override string? UserName { get => base.UserName; set => base.UserName = value; }
        public override string? PhoneNumber { get => base.PhoneNumber; set => base.PhoneNumber = value; }
        public virtual string? DeviceToken { get; set; }
        public List<RefreshToken>? RefreshTokens { get; set; } = [];
        public ICollection<UserRole> UserRoles { get; set; } = [];

        // بيانات إنشاء الحساب وتعديله وحذفه من العرض.
        public string LastAction { get; set; } = null!;
        public int? CreatedUserId { get; set; }
        public User? CreatedBy { get; set; }
        public DateTime CreateDate { get; set; }

        public int? ModifiedUserId { get; set; }
        public User? ModifiedUser { get; set; }
        public DateTime? ModifiedDate { get; set; }

        // التاجر الذي يتبعه الموظف.
        public int? MerchantId { get; set; }
        public User? Merchant { get; set; }

        // إعدادات المندوب وعلاقاته التشغيلية.
        public string? Phone2 { get; set; }
        public double? Latitude { get; set; } // الموقع الحالي للموصل
        public double? Longitude { get; set; } // الموقع الحالي للموصل
        public DeliveryEarningMethod? DeliveryEarningMethod { get; set; }
        public decimal? DeliveryEarningPerOrder { get; set; }
        public Vehicle? Vehicle { get; set; }
        public ICollection<Order> Orders { get; set; } = [];
        public ICollection<DeliveryAreaAssignment> DeliveryAreaAssignments { get; set; } = [];
        public ICollection<DeliveryCashCollection> DeliveryCashCollections { get; set; } = [];

        // إعدادات التاجر وتعيينات النشاط.
        public int FreeDeliveryRetries { get; set; }
        public int FreeReturnRetries { get; set; }
        public ICollection<UserBusinessField> UserBusinessFields { get; set; } = [];
        public ICollection<BusinessAssignment> BusinessAssignments { get; set; } = [];

        // تسويات الحساب المالية.
        public ICollection<Settlement> Settlements { get; set; } = [];


        public void SetDeleted(int? currentUser)
        {
            if (currentUser != null && currentUser != 0)
                ModifiedUserId = currentUser;
            LastAction = LastActionName.Delete;
            ModifiedDate = DateTime.UtcNow;
        }
        public void SetLastUpdatedOn(int? currentUser)
        {
            if (currentUser != null && currentUser != 0)
                ModifiedUserId = currentUser;
            LastAction = LastActionName.Update;
            ModifiedDate = DateTime.UtcNow;
        }
        public void SetCreatedOn(int? currentUser)
        {
            if (currentUser != null && currentUser != 0)
                CreatedUserId = currentUser;
            LastAction = LastActionName.Insert;
            CreateDate = DateTime.UtcNow;

        }
    }
}
