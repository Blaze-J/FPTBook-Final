using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using FPTBook.Data;
using FPTBook.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace FPTBook.Controllers
{
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrdersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ===================== ADMIN / STORE OWNER =====================

        [Authorize(Roles = "Administrator,Store Owner")]
        // GET: Orders
        public async Task<IActionResult> Index(string? status = null)
        {
            var q = _context.Order
                .Include(o => o.Cart).ThenInclude(c => c.CartItems).ThenInclude(ci => ci.Book)
                .Include(o => o.Status)
                .Include(o => o.User)
                .AsQueryable();

            // Store Owner: chỉ thấy đơn có ít nhất 1 item là sách của mình
            if (User.IsInRole("Store Owner"))
            {
                var me = await _userManager.GetUserAsync(User);
                q = q.Where(o => o.Cart.CartItems.Any(ci => ci.Book.StoreOwnerId == me.Id));
            }

            if (!string.IsNullOrWhiteSpace(status))
                q = q.Where(o => o.Status.name == status);

            var orders = await q.OrderByDescending(o => o.DateCheckOut).ToListAsync();
            return View(orders);
        }

        [Authorize(Roles = "Store Owner,Administrator")]
        public async Task<IActionResult> RecordIndex()
        {
            var q = _context.Order
                .Include(o => o.Cart).ThenInclude(c => c.CartItems).ThenInclude(ci => ci.Book)
                .Include(o => o.Status)
                .Include(o => o.User)
                .AsQueryable();

            if (User.IsInRole("Store Owner"))
            {
                var me = await _userManager.GetUserAsync(User);
                q = q.Where(o => o.Cart.CartItems.Any(ci => ci.Book.StoreOwnerId == me.Id));
            }

            return View(await q.OrderByDescending(o => o.DateCheckOut).ToListAsync());
        }

        private async Task<int> GetStatusIdAsync(string name)
            => (await _context.Status.FirstAsync(s => s.name == name)).Id;

        [HttpPost, Authorize(Roles = "Administrator,Store Owner"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int id)
        {
            var o = await _context.Order.FirstOrDefaultAsync(x => x.Id == id);
            if (o == null) return NotFound();
            o.StatusId = await GetStatusIdAsync("Store Owner accept");
            await _context.SaveChangesAsync();
            TempData["Success"] = "Order accepted.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, Authorize(Roles = "Administrator,Store Owner"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Deny(int id)
        {
            var o = await _context.Order.FirstOrDefaultAsync(x => x.Id == id);
            if (o == null) return NotFound();
            o.StatusId = await GetStatusIdAsync("Store Owner denied");
            await _context.SaveChangesAsync();
            TempData["Success"] = "Order denied.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, Authorize(Roles = "Administrator,Store Owner"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var o = await _context.Order.FirstOrDefaultAsync(x => x.Id == id);
            if (o == null) return NotFound();
            o.StatusId = await GetStatusIdAsync("Complete");
            await _context.SaveChangesAsync();
            TempData["Success"] = "Order completed.";
            return RedirectToAction(nameof(Index));
        }

        // ========================== CUSTOMER ==========================

        // Danh sách đơn của chính mình
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> My()
        {
            var me = await _userManager.GetUserAsync(User);

            var orders = await _context.Order
                .Where(o => o.UserId == me.Id)
                .Include(o => o.Status)
                .Include(o => o.Cart).ThenInclude(c => c.CartItems).ThenInclude(ci => ci.Book)
                .OrderByDescending(o => o.DateCheckOut)
                .ToListAsync();

            return View(orders);
        }

        // Hủy đơn khi còn Processing (chờ xác nhận)
        [HttpPost, Authorize(Roles = "Customer"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var me = await _userManager.GetUserAsync(User);
            var order = await _context.Order
                .Include(o => o.Status)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == me.Id);

            if (order == null) return NotFound();

            if (order.Status != null && !string.Equals(order.Status.name, "Processing", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Đơn đã được xác nhận, không thể hủy.";
                return RedirectToAction(nameof(My));
            }

            _context.Order.Remove(order); // muốn giữ lịch sử -> đổi thành đặt Status = "Cancelled"
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã hủy đơn hàng.";
            return RedirectToAction(nameof(My));
        }

        // ==================== CÁC ACTION SẴN CÓ (giữ lại) ====================

        public async Task<IActionResult> Checkout(int bookId)
        {
            ViewBag.book = _context.Book.Include(x => x.Category).Include(x => x.Publisher).FirstOrDefault(x => x.Id == bookId);
            return View();
        }

        public async Task<IActionResult> CheckoutForm()
        {
            var currentUser = HttpContext.User;
            if (currentUser.Identity.IsAuthenticated)
            {
                var userIdClaim = currentUser.FindFirst(ClaimTypes.NameIdentifier);
                ViewData["Cart"] = await _context.Cart
                    .Where(x => x.UserId == userIdClaim.Value && x.IsCheckout == false)
                    .Include(x => x.User)
                    .Include(x => x.CartItems).ThenInclude(x => x.Book).ThenInclude(x => x.Category)
                    .ToListAsync();
            }
            return View();
        }

        [Authorize(Roles = "Store Owner,Administrator")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || _context.Order == null) return NotFound();

            var order = await _context.Order
                .Include(o => o.Cart).ThenInclude(c => c.CartItems).ThenInclude(ci => ci.Book)
                .Include(o => o.Status)
                .Include(o => o.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (order == null) return NotFound();
            return View(order);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> CartIndex(int? id)
        {
            if (id != null)
            {
                IEnumerable<Cart> applicationDbContext = _context.Cart
                    .Include(o => o.CartItems).ThenInclude(x => x.Book).ThenInclude(x => x.Category)
                    .Where(x => x.Id == id);
                return View(applicationDbContext);
            }

            var currentUser = HttpContext.User;
            if (currentUser.Identity.IsAuthenticated)
            {
                var userIdClaim = currentUser.FindFirst(ClaimTypes.NameIdentifier);
                IEnumerable<Cart> applicationDbContext = _context.Cart
                    .Include(o => o.CartItems).ThenInclude(x => x.Book).ThenInclude(x => x.Category)
                    .Where(x => x.IsCheckout == false && x.UserId == userIdClaim.Value);
                return View(applicationDbContext);
            }

            return Problem();
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> AddCart(int BookID, int quantity)
        {
            if (_context.Book.Any(x => x.Id == BookID))
            {
                var currentUser = HttpContext.User;
                if (currentUser.Identity.IsAuthenticated)
                {
                    var userIdClaim = currentUser.FindFirst(ClaimTypes.NameIdentifier);
                    var exitCart = _context.Cart.FirstOrDefault(x => x.UserId == userIdClaim.Value && x.IsCheckout == false);
                    if (exitCart == null)
                    {
                        var cart = new Cart() { IsCheckout = false, UserId = userIdClaim.Value };
                        _context.Cart.Add(cart);
                        _context.SaveChanges();
                        exitCart = _context.Cart.FirstOrDefault(x => x.UserId == userIdClaim.Value && x.IsCheckout == false);
                    }

                    var exitsCartItem = _context.CartItem.FirstOrDefault(x => x.BookID == BookID && x.CartID == exitCart.Id && exitCart.UserId == userIdClaim.Value && exitCart.IsCheckout == false);
                    if (exitsCartItem == null)
                    {
                        var newCartItem = new CartItem() { BookID = BookID, CartID = exitCart.Id, quantity = quantity };
                        _context.CartItem.Add(newCartItem);
                        _context.SaveChanges();
                    }
                    else
                    {
                        exitsCartItem.quantity = quantity;
                        _context.CartItem.Update(exitsCartItem);
                        _context.SaveChanges();
                    }
                    return RedirectToAction(nameof(CartIndex));
                }
            }
            return Problem("Can't find book ID");
        }

        // =============== CHECKOUT (POST) — thêm thông báo & chuyển My Orders ===============
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Checkout([Bind("Address,Phone")] Order order)
        {
            var processing = _context.Status.FirstOrDefault(x => x.name == "Processing")
                             ?? _context.Status.FirstOrDefault(x => x.name == "processing");
            if (processing == null) return Problem("Không tìm thấy trạng thái 'Processing'.");

            order.StatusId = processing.Id;

            if (ModelState.IsValid)
            {
                var currentUser = HttpContext.User;
                if (currentUser.Identity.IsAuthenticated)
                {
                    var userIdClaim = currentUser.FindFirst(ClaimTypes.NameIdentifier);
                    var cart = _context.Cart.FirstOrDefault(x => x.IsCheckout == false && x.UserId == userIdClaim.Value);
                    if (cart == null) return Problem("Cart is empty.");

                    order.CartID = cart.Id;
                    cart.IsCheckout = true;
                    order.DateCheckOut = DateTime.Now;
                    order.UserId = userIdClaim.Value;

                    _context.Cart.Update(cart);
                    _context.Order.Add(order);
                    _context.SaveChanges();

                    TempData["Success"] = "Tạo đơn hàng thành công!";
                    return RedirectToAction("My", "Orders");
                }
            }

            return RedirectToAction(nameof(CheckoutForm));
        }

        // =================== CRUD mặc định (giữ nguyên) ===================

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || _context.Order == null) return NotFound();

            var order = await _context.Order.FindAsync(id);
            if (order == null) return NotFound();

            return View(order);
        }

        [Authorize(Roles = "Administrator")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("UserId,StatusId,DateCheckOut,bookID")] Order order)
        {
            if (id != order.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(order);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!OrderExists(order.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["StatusId"] = new SelectList(_context.Status, "Id", "Id", order.StatusId);
            ViewData["UserId"] = new SelectList(_context.Users, "Id", "Id", order.UserId);
            return View(order);
        }

        [Authorize(Roles = "Store Owner,Administrator")]
        public async Task<IActionResult> ChangeStatus(int? id)
        {
            if (id == null || _context.Order == null) return NotFound();

            var order = await _context.Order.FindAsync(id);
            if (order == null) return NotFound();

            ViewData["StatusId"] = new SelectList(_context.Status, "Id", "name", order.StatusId);
            return View(order);
        }

        [Authorize(Roles = "Store Owner,Administrator")]
        [HttpPost, ActionName("ChangeStatus")]
        public async Task<IActionResult> ChangeStatus(int id, [Bind("Id,StatusId,UserId,Address,Phone,CartID,bookID,DateCheckOut,Quantity")] Order order)
        {
            if (id != order.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(order);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!OrderExists(order.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(RecordIndex));
            }

            ViewData["StatusId"] = new SelectList(_context.Status, "Id", "Id", order.StatusId);
            return View(order);
        }

        public async Task<IActionResult> DeleteCart(int? id)
        {
            if (id == null) return NotFound();

            var cart = _context.CartItem.FirstOrDefault(x => x.Id == id);
            if (cart == null) return NotFound();

            _context.CartItem.Remove(cart);
            _context.SaveChanges();

            return RedirectToAction(nameof(CartIndex));
        }

        public async Task<IActionResult> ChangeQuantity(int id, int quantity)
        {
            var cart = _context.CartItem.FirstOrDefault(x => x.Id == id);
            if (cart == null) return NotFound();

            cart.quantity = quantity;
            _context.CartItem.Update(cart);
            _context.SaveChanges();

            return RedirectToAction(nameof(CartIndex));
        }

        [Authorize(Roles = "Store Owner,Administrator")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || _context.Order == null) return NotFound();

            var order = await _context.Order
                .Include(o => o.Cart)
                .Include(o => o.Status)
                .Include(o => o.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (order == null) return NotFound();
            return View(order);
        }

        [Authorize(Roles = "Store Owner,Administrator")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (_context.Order == null) return Problem("Entity set 'ApplicationDbContext.Order' is null.");

            var order = await _context.Order.FindAsync(id);
            if (order != null) _context.Order.Remove(order);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool OrderExists(int id)
            => (_context.Order?.Any(e => e.Id == id)).GetValueOrDefault();
    }
}
