using System.ComponentModel.DataAnnotations.Schema;

namespace backend.Models
{
    public static class FriendStatus
    {
        public const string Pending = "pending";
        public const string Accepted = "accepted";
    }

    [Table("friendship")]
    public class Friendship
    {
        [Column("id")]
        public int Id { get; set; }
        [Column("requester_id")]
        public int RequesterId { get; set; }
        [Column("addressee_id")]
        public int AddresseeId { get; set; }
        [Column("status")]
        public string Status { get; set; } = FriendStatus.Pending;
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
