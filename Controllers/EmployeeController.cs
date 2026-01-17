using DoAnCoSo.Models;
using DoAnCoSo.Utilities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace DoAnCoSo.Controllers
{
    public class EmployeeController : Controller
    {
        private readonly AppDbContext _context;

        public EmployeeController(AppDbContext context)
        {
            _context = context;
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
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            
            return null;
        }

        // GET: Employee
        public async Task<IActionResult> Index(string searchString)
        {
            var authResult = CheckAdminAccess();
            if (authResult != null)
                return authResult;
                
            ViewData["CurrentFilter"] = searchString;

            var query = _context.Employees
                .Include(e => e.User)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(e => e.Name.Contains(searchString) || 
                                        e.User.Username.Contains(searchString));
            }

            return View(await query.OrderBy(e => e.Name).ToListAsync());
        }

        // GET: Employee/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            var authResult = CheckAdminAccess();
            if (authResult != null)
                return authResult;
                
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _context.Employees
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.EmployeeID == id);

            if (employee == null)
            {
                return NotFound();
            }

            return View(employee);
        }

        // GET: Employee/Create
        public IActionResult Create()
        {
            var authResult = CheckAdminAccess();
            if (authResult != null)
                return authResult;
                
            ViewData["Roles"] = new SelectList(new[] { "admin", "staff" }, "staff");
            return View();
        }

        // POST: Employee/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name")] Employee employee, string username, string password, string role)
        {
            var authResult = CheckAdminAccess();
            if (authResult != null)
                return authResult;
                
            if (ModelState.IsValid)
            {
                // Check if username already exists
                bool usernameExists = await _context.Users.AnyAsync(u => u.Username == username);
                if (usernameExists)
                {
                    ModelState.AddModelError("", "Username already exists. Please choose another username.");
                    ViewData["Roles"] = new SelectList(new[] { "admin", "staff" }, role);
                    return View(employee);
                }
                
                // Create new user
                string salt = PasswordHasher.GenerateSalt();
                string passwordHash = PasswordHasher.HashPassword(password, salt);
                
                var user = new User
                {
                    Username = username,
                    PasswordHash = passwordHash,
                    PasswordSalt = salt,
                    Role = role
                };
                
                _context.Add(user);
                await _context.SaveChangesAsync();
                
                // Assign user to employee
                employee.UserID = user.UserID;
                _context.Add(employee);
                await _context.SaveChangesAsync();
                
                TempData["SuccessMessage"] = "Employee created successfully.";
                return RedirectToAction(nameof(Index));
            }
            
            ViewData["Roles"] = new SelectList(new[] { "admin", "staff" }, role);
            return View(employee);
        }

        // GET: Employee/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            var authResult = CheckAdminAccess();
            if (authResult != null)
                return authResult;
                
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _context.Employees
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.EmployeeID == id);
                
            if (employee == null)
            {
                return NotFound();
            }
            
            ViewData["Roles"] = new SelectList(new[] { "admin", "staff" }, employee.User?.Role);
            return View(employee);
        }

        // POST: Employee/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("EmployeeID,Name,UserID")] Employee employee, string username, string password, string role)
        {
            var authResult = CheckAdminAccess();
            if (authResult != null)
                return authResult;
                
            if (id != employee.EmployeeID)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Get the associated user
                    var user = await _context.Users.FindAsync(employee.UserID);
                    if (user == null)
                    {
                        return NotFound();
                    }
                    
                    // Check if username already exists and is not the current user
                    bool usernameExists = await _context.Users
                        .AnyAsync(u => u.Username == username && u.UserID != user.UserID);
                        
                    if (usernameExists)
                    {
                        ModelState.AddModelError("", "Username already exists. Please choose another username.");
                        ViewData["Roles"] = new SelectList(new[] { "admin", "staff" }, role);
                        return View(employee);
                    }
                    
                    // Update user
                    user.Username = username;
                    user.Role = role;
                    
                    // Update password if one was provided
                    if (!string.IsNullOrEmpty(password))
                    {
                        string salt = PasswordHasher.GenerateSalt();
                        string passwordHash = PasswordHasher.HashPassword(password, salt);
                        
                        user.PasswordHash = passwordHash;
                        user.PasswordSalt = salt;
                    }
                    
                    _context.Update(user);
                    _context.Update(employee);
                    await _context.SaveChangesAsync();
                    
                    TempData["SuccessMessage"] = "Employee updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EmployeeExists(employee.EmployeeID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            
            ViewData["Roles"] = new SelectList(new[] { "admin", "staff" }, role);
            return View(employee);
        }

        // GET: Employee/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            var authResult = CheckAdminAccess();
            if (authResult != null)
                return authResult;
                
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _context.Employees
                .Include(e => e.User)
                .FirstOrDefaultAsync(m => m.EmployeeID == id);
                
            if (employee == null)
            {
                return NotFound();
            }

            return View(employee);
        }

        // POST: Employee/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var authResult = CheckAdminAccess();
            if (authResult != null)
                return authResult;
                
            // Check if trying to delete the current logged-in user
            int? currentUserId = HttpContext.Session.GetInt32("UserID");
            var employee = await _context.Employees
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.EmployeeID == id);
                
            if (employee == null)
            {
                return NotFound();
            }
            
            if (currentUserId.HasValue && employee.UserID == currentUserId.Value)
            {
                ModelState.AddModelError("", "You cannot delete your own account.");
                return View(employee);
            }
            
            // Get related user to delete
            var user = employee.User;
            
            if (user != null)
            {
                _context.Users.Remove(user);
            }
            
            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = "Employee deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        private bool EmployeeExists(int id)
        {
            return _context.Employees.Any(e => e.EmployeeID == id);
        }
    }
} 