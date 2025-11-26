using FPTBook.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FPTBook.Data
{
    // DbContext dùng cho cả Identity + các bảng nghiệp vụ
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        // DbSet KHỚP với cách các controller đang gọi (_context.Book, _context.Category, ...)
        public DbSet<Book> Book { get; set; } = null!;
        public DbSet<Category> Category { get; set; } = null!;
        public DbSet<Publisher> Publisher { get; set; } = null!;
        public DbSet<Cart> Cart { get; set; } = null!;
        public DbSet<CartItem> CartItem { get; set; } = null!;
        public DbSet<Order> Order { get; set; } = null!;
        public DbSet<Status> Status { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Cart 1 - n CartItem
            builder.Entity<Cart>()
                   .HasMany(c => c.CartItems)
                   .WithOne(ci => ci.Cart)
                   .HasForeignKey(ci => ci.CartID)
                   .OnDelete(DeleteBehavior.Cascade);

            // CartItem -> Book (n - 1)
            builder.Entity<CartItem>()
                   .HasOne(ci => ci.Book)
                   .WithMany()
                   .HasForeignKey(ci => ci.BookID)
                   .OnDelete(DeleteBehavior.Cascade);
        }

    }
}
