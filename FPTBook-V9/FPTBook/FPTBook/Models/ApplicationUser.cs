using Microsoft.AspNetCore.Identity;

namespace FPTBook.Models
{
    // User kế thừa IdentityUser để EF Core Identity tạo bảng AspNetUsers
    public class ApplicationUser : IdentityUser
    {
        // Cho phép null để tránh lỗi "required" khi chưa có dữ liệu seed
        public string? FullName { get; set; }
        public string? Home_Address { get; set; }
    }
}
