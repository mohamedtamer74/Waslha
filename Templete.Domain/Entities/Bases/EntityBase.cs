
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace Templete.Domain.Bases
{
    public class EntityBase : IEntity
    {
        [Key]
        public int Id { get; set; }
        public string LastAction { get; set; } = null!;

        public int? CreatedUserId { get; set; }
        [ForeignKey(nameof(CreatedUserId))]
        public User? CreatedBy { get; set; }
        public DateTime CreateDate { get; set; }

        public int? ModifiedUserId { get; set; }
        [ForeignKey(nameof(ModifiedUserId))]
        public User? ModifiedUser { get; set; }
        public DateTime? ModifiedDate { get; set; }

        public void SetDeleted(int? currentUser)
        {
            if (currentUser != null && currentUser != 0)
                ModifiedUserId = currentUser;
            LastAction = LastActionName.Delete;
            ModifiedDate = DateTime.Now;
        }
        public void SetLastUpdatedOn(int? currentUser)
        {
            if (currentUser != null && currentUser != 0)
                ModifiedUserId = currentUser;
            LastAction = LastActionName.Update;
            ModifiedDate = DateTime.Now;
        }
        public void SetCreatedOn(int? currentUser)
        {
            if (currentUser != null && currentUser != 0)
                CreatedUserId = currentUser;
            LastAction = LastActionName.Insert;
            CreateDate = DateTime.Now;

        }
    }
}
