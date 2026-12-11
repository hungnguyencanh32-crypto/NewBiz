
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;
using NewBiz.Utilities;
using System.Security.Claims;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class LoginController : Controller
    {
        private readonly DataContext _context;

        // Cookie tạm dùng riêng cho đăng nhập Google
        private const string GoogleExternalScheme = "GoogleExternal";

        public LoginController(DataContext context)
        {
            _context = context;
        }

        // 1. Hiển thị trang đăng nhập
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Index()
        {
            return View();
        }

        // 2. Xử lý đăng nhập bằng tài khoản SQL
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AdminUser user)
        {
            if (string.IsNullOrWhiteSpace(user.UserName) ||
                string.IsNullOrWhiteSpace(user.Password))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin!";
                return View(user);
            }

            // Giữ MD5 để tương thích tài khoản hiện tại
            string pwHash = Functions.MD5Hash(user.Password);

            var checkLogin = await _context.AdminUsers
                .FirstOrDefaultAsync(m =>
                    m.UserName == user.UserName &&
                    m.Password == pwHash &&
                    m.IsActive == true);

            if (checkLogin == null)
            {
                ViewBag.Error =
                    "Tài khoản hoặc mật khẩu không chính xác!";
                return View(user);
            }

            // Đăng nhập và lưu Role vào Cookie
            await SignInUserAsync(checkLogin);

            // Chuyển hướng dựa trên Role trong SQL
            return RedirectByRole(checkLogin.Role);
        }

        // 3. Hàm tạo Cookie Authentication
        private async Task SignInUserAsync(AdminUser user)
        {
            string role = user.Role == "Admin"
                ? "Admin"
                : "User";

            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.UserID.ToString()
                ),

                new Claim(
                    ClaimTypes.Name,
                    user.UserName ?? ""
                ),

                new Claim(
                    ClaimTypes.Email,
                    user.Email ?? ""
                ),

                new Claim(
                    ClaimTypes.Role,
                    role
                )
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            var principal = new ClaimsPrincipal(identity);

            var properties = new AuthenticationProperties
            {
                IsPersistent = false
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                properties
            );

            // Giữ Session cho giao diện cũ
            HttpContext.Session.SetString(
                "AdminName",
                user.UserName ?? ""
            );
        }

        // 4. Chuyển hướng theo quyền
        private IActionResult RedirectByRole(string? role)
        {
            if (role == "Admin")
            {
                return RedirectToAction(
                    "Index",
                    "Home",
                    new { area = "Admin" }
                );
            }

            return RedirectToAction(
                "Index",
                "Home",
                new { area = "" }
            );
        }

        // 5. Đăng xuất
        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            HttpContext.Session.Clear();

            return RedirectToAction(
                "Index",
                "Home",
                new { area = "" }
            );
        }

        // 6. Bắt đầu đăng nhập Google
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public IActionResult ExternalLogin(string provider)
        {
            if (provider != "Google")
            {
                return BadRequest(
                    "Nhà cung cấp đăng nhập không hợp lệ."
                );
            }

            var redirectUrl = Url.Action(
                nameof(ExternalLoginCallback),
                "Login",
                new { area = "Admin" }
            );

            var properties = new AuthenticationProperties
            {
                RedirectUri = redirectUrl
            };

            return Challenge(properties, "Google");
        }

        // 7. Nhận kết quả đăng nhập Google
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ExternalLoginCallback()
        {
            var result = await HttpContext.AuthenticateAsync(
                GoogleExternalScheme
            );

            if (!result.Succeeded ||
                result.Principal == null)
            {
                TempData["Error"] =
                    "Đăng nhập Google không thành công.";

                return RedirectToAction(nameof(Index));
            }

            var email = result.Principal
                .FindFirst(ClaimTypes.Email)?.Value;

            if (string.IsNullOrWhiteSpace(email))
            {
                await HttpContext.SignOutAsync(
                    GoogleExternalScheme
                );

                TempData["Error"] =
                    "Không lấy được email từ Google.";

                return RedirectToAction(nameof(Index));
            }

            // Tìm tài khoản nội bộ đã đăng ký bằng email
            var checkUser = await _context.AdminUsers
                .FirstOrDefaultAsync(m =>
                    m.Email == email &&
                    m.IsActive == true);

            if (checkUser == null)
            {
                await HttpContext.SignOutAsync(
                    GoogleExternalScheme
                );

                TempData["Error"] =
                    "Email Google chưa có tài khoản trong hệ thống.";

                return RedirectToAction(nameof(Index));
            }

            // Tạo Cookie đăng nhập của NewBiz
            await SignInUserAsync(checkUser);

            // Xóa Cookie xác thực Google tạm
            await HttpContext.SignOutAsync(
                GoogleExternalScheme
            );

            return RedirectByRole(checkUser.Role);
        }
    }
}
