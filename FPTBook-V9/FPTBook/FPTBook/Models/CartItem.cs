using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FPTBook.Models
{
    public class CartItem
    {
        [Key]
        public int Id { get; set; }

        // FK -> Cart
        [Required]
        public int CartID { get; set; }

        [ForeignKey(nameof(CartID))]
        public Cart Cart { get; set; } = null!;

        // FK -> Book
        [Required]
        public int BookID { get; set; }

        [ForeignKey(nameof(BookID))]
        public Book Book { get; set; } = null!;

        public int quantity { get; set; }
    }
}
