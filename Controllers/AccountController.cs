using DoAnCoSo.Models;
using DoAnCoSo.Utilities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace DoAnCoSo.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AccountController(AppDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        // GET: Account/Login
        public IActionResult Login()
        {
            if (IsUserLoggedIn())
            {
                // Chuyển hướng theo role nếu đã đăng nhập
                var role = HttpContext.Session.GetString("Role");
                if (!string.IsNullOrEmpty(role) && role.ToLower() == "admin")
                    return RedirectToAction("Index", "ImportRequest");
                else
                    return RedirectToAction("Index", "Product");
            }
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == model.Username);

                if (user != null && PasswordHasher.VerifyPassword(model.Password, user.PasswordHash, user.PasswordSalt))
                {
                    // Store user data in session
                    HttpContext.Session.SetInt32("UserID", user.UserID);
                    HttpContext.Session.SetString("Username", user.Username);
                    HttpContext.Session.SetString("Role", user.Role);

                    // Đăng nhập thành công, tạo claims cho phân quyền
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.Name, user.Username),
                        new Claim(ClaimTypes.Role, user.Role)
                    };
                    var identity = new ClaimsIdentity(claims, "login");
                    await HttpContext.SignInAsync(new ClaimsPrincipal(identity));

                    // If remember me is checked, create a persistent cookie
                    if (model.RememberMe)
                    {
                        var cookieOptions = new CookieOptions
                        {
                            Expires = DateTime.Now.AddDays(30),
                            HttpOnly = true,
                            Secure = _httpContextAccessor.HttpContext.Request.IsHttps
                        };
                        Response.Cookies.Append("UserID", user.UserID.ToString(), cookieOptions);
                    }

                    // Chuyển hướng theo role
                    if (user.Role.ToLower() == "admin")
                        return RedirectToAction("Index", "ImportRequest");
                    else
                        return RedirectToAction("Index", "Product");
                }

                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng");
            }
            return View(model);
        }

        // GET: Account/Logout
        public async Task<IActionResult> Logout()
        {
            // Clear the session
            HttpContext.Session.Clear();

            // Clear the cookies
            if (Request.Cookies["UserID"] != null)
            {
                Response.Cookies.Delete("UserID");
            }

            // Đăng xuất claims
            await HttpContext.SignOutAsync();

            return RedirectToAction("Login");
        }

        // GET: Account/AccessDenied
        public IActionResult AccessDenied()
        {
            return View();
        }

        // Helper method to check if a user is logged in
        private bool IsUserLoggedIn()
        {
            return HttpContext.Session.GetInt32("UserID").HasValue ||
                   !string.IsNullOrEmpty(Request.Cookies["UserID"]);
        }

        // Check if the user is an admin
        private bool IsAdmin()
        {
            string role = HttpContext.Session.GetString("Role");
            return !string.IsNullOrEmpty(role) && role.ToLower() == "admin";
        }

        // Authorization filter to check admin access
        private IActionResult CheckAdminAccess()
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login");
            }

            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied");
            }

            return null;
        }

        // GET: Account/Register
        public IActionResult Register()
        {
            var authResult = CheckAdminAccess();
            if (authResult != null)
                return authResult;

            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            var authResult = CheckAdminAccess();
            if (authResult != null)
                return authResult;

            if (ModelState.IsValid)
            {
                // Check if username already exists
                bool usernameExists = await _context.Users.AnyAsync(u => u.Username == model.Username);
                if (usernameExists)
                {
                    ModelState.AddModelError("Username", "Tên đăng nhập đã tồn tại. Vui lòng chọn tên khác.");
                    return View(model);
                }

                // Create new user
                string salt = PasswordHasher.GenerateSalt();
                string passwordHash = PasswordHasher.HashPassword(model.Password, salt);

                var user = new User
                {
                    Username = model.Username,
                    PasswordHash = passwordHash,
                    PasswordSalt = salt,
                    Role = "staff"  // Default to staff role for new registrations
                };

                _context.Add(user);
                await _context.SaveChangesAsync();

                // Create employee record
                var employee = new Employee
                {
                    Name = model.Name,
                    UserID = user.UserID
                };

                _context.Add(employee);
                await _context.SaveChangesAsync();

                // Set success message
                TempData["SuccessMessage"] = "Tạo nhân viên thành công.";

                // Redirect to employee list page
                return RedirectToAction("Index", "Employee");
            }

            return View(model);
        }
    }
}