using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using FPTBook.Data;
using FPTBook.Models;

namespace FPTBook.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index(string? id, [FromQuery] string? search, int? page)
        {
            // Trang mặc định
            var pageNumber = (page is null || page <= 0) ? 1 : page.Value;
            const int pageSize = 6;

            // Base query: chỉ lấy sách thuộc Category không phải "request" (null-check Category)
            IQueryable<Book> query = _context.Book
                .Include(b => b.Category)
                .Where(b => b.Category != null && !b.Category.IsRequest);

            // Lọc theo category (nếu có id)
            if (!string.IsNullOrWhiteSpace(id))
                query = query.Where(b => b.CategoryId == id);

            // Tìm kiếm theo tiêu đề (nếu có)
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(b => b.Title.Contains(search));

            // Tính tổng trang theo dữ liệu đã lọc
            var totalCount = await query.CountAsync();
            var maxPage = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (maxPage == 0) maxPage = 1; // tránh 0 trang

            // Nếu người dùng truyền page lớn hơn maxPage thì đưa về trang cuối
            if (pageNumber > maxPage) pageNumber = maxPage;

            // Phân trang
            var items = await query
                .OrderBy(b => b.Title)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .AsNoTracking()
                .ToListAsync();

            // ViewData / ViewBag cho View
            ViewData["MaxPage"] = maxPage;
            ViewData["CurrentPage"] = pageNumber;
            ViewData["Search"] = search ?? string.Empty;
            ViewData["CurrentCategory"] = id ?? string.Empty;
            ViewData["Category"] = await _context.Category
                .Where(c => !c.IsRequest)
                .AsNoTracking()
                .ToListAsync();

            return View(items);
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
            => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
