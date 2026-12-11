
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;
using NewBiz.Utilities;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class RegisterController : Controller
    {
        private readonly DataContext _context;

        public RegisterController(DataContext context)
        {
            _context = context;
        }

        // 1. Hiển thị trang đăng ký
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Index()
        {
            ViewBag.IsAdmin = User.IsInRole("Admin");
            return View();
        }

        // 2. Xử lý đăng ký tài khoản
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            [Bind("UserName,Email,Password,Role")] AdminUser user)
        {
            bool isAdmin = User.IsInRole("Admin");

            ViewBag.IsAdmin = isAdmin;

            // Kiểm tra dữ liệu nhập
            if (string.IsNullOrWhiteSpace(user.UserName) ||
                string.IsNullOrWhiteSpace(user.Email) ||
                string.IsNullOrWhiteSpace(user.Password))
            {
                ViewBag.Error =
                    "Vui lòng nhập đầy đủ thông tin!";
                return View(user);
            }

            // Chỉ Admin mới được chọn Role
            string requestedRole = user.Role;

            user.Role = isAdmin && requestedRole == "Admin"
                ? "Admin"
                : "User";

            // Các trường này được thiết lập ở server
            user.IsActive = true;
            user.CreatedDate = DateTime.Now;

            // Không kiểm tra các trường do server tự quản lý
            ModelState.Remove(nameof(AdminUser.Role));
            ModelState.Remove(nameof(AdminUser.IsActive));
            ModelState.Remove(nameof(AdminUser.CreatedDate));

            if (!ModelState.IsValid)
            {
                return View(user);
            }

            // Kiểm tra tên đăng nhập đã tồn tại chưa
            bool exists = await _context.AdminUsers
                .AnyAsync(m => m.UserName == user.UserName);

            if (exists)
            {
                ViewBag.Error =
                    "Tên tài khoản này đã tồn tại!";
                return View(user);
            }

            // Kiểm tra email đã tồn tại chưa
            bool emailExists = await _context.AdminUsers
                .AnyAsync(m => m.Email == user.Email);

            if (emailExists)
            {
                ViewBag.Error =
                    "Email này đã được sử dụng!";
                return View(user);
            }

            // Giữ MD5 để tương thích đăng nhập hiện tại
            user.Password = Functions.MD5Hash(user.Password);

            // Lưu tài khoản vào SQL Server
            _context.AdminUsers.Add(user);
            await _context.SaveChangesAsync();

            if (isAdmin)
            {
                TempData["Success"] =
                    "Tạo tài khoản thành công!";

                return RedirectToAction(
                    "Index", "Account",
                    new { area = "Admin" }
                );
            }

            TempData["Success"] =
                "Đăng ký thành công! Vui lòng đăng nhập.";

            return RedirectToAction(
                "Index", "Login",
                new { area = "Admin" }
            );
        }
    }
}
