using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FPTBook.Models
{
    public class Cart
    {
        [Key]
        public int Id { get; set; }

        // User (AspNetUsers)
        [Required]
        public string UserId { get; set; } = null!;

        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; } = null!;

        // Trạng thái thanh toán (nếu dự án có dùng)
        public bool IsCheckout { get; set; }

        // >>> THÊM COLLECTION NÀY để View dùng Cart.CartItems
        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    }
}
