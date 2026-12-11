
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ContactController : Controller
    {
        private readonly DataContext _context;

        public ContactController(DataContext context)
        {
            _context = context;
        }

        // 1. Danh sách phản hồi
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var contacts = await _context.tblContacts
                .AsNoTracking()
                .OrderByDescending(c => c.CreatedDate)
                .ToListAsync();

            // Danh sách email đang bị chặn
            var blockedEmails = await _context.BlockedEmails
                .AsNoTracking()
                .Select(b => b.Email)
                .ToListAsync();

            ViewBag.BlockedEmails = blockedEmails;

            return View(contacts);
        }

        // 2. Xem chi tiết và đánh dấu đã đọc
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var contact = await _context.tblContacts.FindAsync(id);

            if (contact == null)
                return NotFound();

            if (contact.IsRead != true)
            {
                contact.IsRead = true;
                await _context.SaveChangesAsync();
            }

            return View(contact);
        }

        // 3. Xóa phản hồi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var contact = await _context.tblContacts.FindAsync(id);

            if (contact == null)
                return NotFound();

            _context.tblContacts.Remove(contact);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã xóa phản hồi thành công!";

            return RedirectToAction(nameof(Index));
        }

        // 4. Chặn email người gửi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Block(int id)
        {
            var contact = await _context.tblContacts
                .FindAsync(id);

            if (contact == null)
                return NotFound();

            string email = (contact.Email ?? "")
                .Trim()
                .ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(email))
            {
                TempData["Error"] = "Phản hồi không có email hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            bool isBlocked = await _context.BlockedEmails
                .AnyAsync(b => b.Email == email);

            if (!isBlocked)
            {
                var blocked = new BlockedEmail
                {
                    Email = email,
                    BlockedAt = DateTime.Now,
                    Reason = "Bị chặn bởi quản trị viên"
                };

                _context.BlockedEmails.Add(blocked);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Đã chặn email: " + email;

            return RedirectToAction(nameof(Index));
        }

        // 5. Bỏ chặn email
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unblock(int id)
        {
            var contact = await _context.tblContacts
                .FindAsync(id);

            if (contact == null)
                return NotFound();

            string email = (contact.Email ?? "")
                .Trim()
                .ToLowerInvariant();

            var blocked = await _context.BlockedEmails
                .FirstOrDefaultAsync(b => b.Email == email);

            if (blocked != null)
            {
                _context.BlockedEmails.Remove(blocked);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Đã bỏ chặn email: " + email;

            return RedirectToAction(nameof(Index));
        }
    }
}
