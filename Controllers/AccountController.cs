using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ParkingSystem.Models;
using ParkingSystem.ViewModels;
using System.Threading.Tasks;
using ParkingSystem.Services;
using Microsoft.EntityFrameworkCore;
using ParkingSystem.Data;
using Microsoft.AspNetCore.Authorization;
using System.Net.Mail;
using System.Net;
using System.Security.Claims;


namespace ParkingSystem.Controllers
{

    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IWebHostEnvironment _env;
        private readonly ApplicationDbContext _context;

        public AccountController(
            UserManager<ApplicationUser> userManager, IWebHostEnvironment env, ApplicationDbContext context,
            SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _env = env;
            _context = context;
        }

        // =========================
        // REGISTER PAGE
        // =========================
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // =========================
        // REGISTER LOGIC
        // =========================
        
        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    FullName = model.FullName,
                    UserName = model.Email,
                    Email = model.Email
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    // 🔐 Generate token
                    var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

                    var confirmationLink = Url.Action(
                        "ConfirmEmail",
                        "Account",
                        new { userId = user.Id, token = token },
                        Request.Scheme
                    );

                    // 📧 SEND EMAIL HERE ✅
                    var emailSender = new EmailSender();

                    await emailSender.SendEmailAsync(
                        user.Email,
                        "Confirm your email",
                        $"Please confirm your account by clicking here: <a href='{confirmationLink}'>Click here</a>"
                    );

                    return View("RegistrationSuccessful");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }

            return View(model);
        }

        // =========================
        // CONFIRM EMAIL
        // =========================
        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            if (userId == null || token == null)
                return View("Error");

            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
                return View("Error");

            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (result.Succeeded)
                return View("ConfirmEmail");

            return View("Error");
        }

        // =========================
        // LOGIN PAGE
        // =========================
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // =========================
        // LOGIN LOGIC
        // =========================
        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var result = await _signInManager.PasswordSignInAsync(
                    model.Email,
                    model.Password,
                    model.RememberMe,
                    false
                );

                if (result.Succeeded)
                {
                    return RedirectToAction("Index", "Home");
                }

                ModelState.AddModelError("", "Invalid login attempt");
            }

            return View(model);
        }

        // =========================
        // VIEW PROFILE
        // =========================

        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);   //return current logged in user
            return View(user);
        }

        // =========================
        // EDIT PROFILE VIEW
        // =========================

        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            return View(user);
        }

        // =========================
        // EDIT PROFILE LOGIC
        // =========================

        [HttpPost]
        public async Task<IActionResult> EditProfile(ApplicationUser model, IFormFile imageFile, string newPassword)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null) return NotFound();

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.PhoneNumber = model.PhoneNumber;
            user.Address = model.Address;

            // IMAGE UPLOAD
            if (imageFile != null)
            {
                string folder = Path.Combine(_env.WebRootPath, "images/users");
                Directory.CreateDirectory(folder);

                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                string path = Path.Combine(folder, fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                user.ProfileImage = "/images/users/" + fileName;
            }

            // UPDATE USER
            await _userManager.UpdateAsync(user);

            // PASSWORD UPDATE
            if (!string.IsNullOrEmpty(newPassword))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                await _userManager.ResetPasswordAsync(user, token, newPassword);
            }

            return RedirectToAction("Profile");
        }



        // =========================
        // CALCULATE REFUND FUNCTION
        // =========================
        private decimal CalculateRefund(decimal totalAmount, DateTime startTime)
        {
            var now = DateTime.Now;
            var diff = startTime - now;

            if (diff.TotalHours >= 24)
                return totalAmount * 0.90m;

            if (diff.TotalHours >= 12)
                return totalAmount * 0.75m;

            if (diff.TotalHours >= 6)
                return totalAmount * 0.50m;

            if (diff.TotalHours >= 1)
                return totalAmount * 0.25m;

            return 0; // no refund
        }

        // =========================
        // USER BOOKING HISTORY
        // =========================
        public async Task<IActionResult> MyBookings()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }
            var bookings = _context.Bookings
                .Include(b => b.BookingSlots)
                    .ThenInclude(bs => bs.Slot)
                        .ThenInclude(s => s.ParkingArea)
                .Where(b => b.UserId == user.Id)
                .OrderByDescending(b => b.StartTime)
                .ToList();

            foreach (var b in bookings)
            {
                // 🔥 Only calculate once
                if (b.RefundPreview == null)
                {
                    b.RefundPreview = CalculateRefund(b.TotalAmount, b.StartTime);
                }
            }

            await _context.SaveChangesAsync(); // 🔥 save fixed value

            return View(bookings);
        }

        // =========================
        // LOGOUT
        // =========================
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // =========================
        // FORGOT PASSWORD VIEW
        // =========================
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // =========================
        // POST: FORGOT PASSWORD
        // =========================
        [HttpPost]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                // Don't reveal user existence
                return RedirectToAction("ForgotPasswordConfirmation");
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            var resetLink = Url.Action("ResetPassword", "Account",
                new { token, email = user.Email }, Request.Scheme);

            await SendResetEmail(user.Email, resetLink);

            return RedirectToAction("ForgotPasswordConfirmation");
        }

        // =========================
        // SEND RESET EMAIL
        // =========================
        private async Task SendResetEmail(string email, string link)
        {
            string fromEmail = "shahriarimran2002@gmail.com";          // 🔥 your email
            string appPassword = "uxanihdkpniphluk";
            var subject = "Reset Your Password";

            var body = $@"
                <h3>Password Reset Request</h3>
                <p>Click the button below to reset your password:</p>

                <a href='{link}' 
                   style='padding:10px 20px; background:#28a745; color:white; text-decoration:none; border-radius:5px;'>
                   Reset Password
                </a>

                <p>If you did not request this, please ignore this email.</p>
            ";

            var smtp = new SmtpClient("smtp.gmail.com", 587)
            {
                Credentials = new NetworkCredential(fromEmail, appPassword),
                EnableSsl = true
            };

            var mail = new MailMessage
            {
                From = new MailAddress(fromEmail),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };

            mail.To.Add(email);

            await smtp.SendMailAsync(mail);
        }


        // ====================================
        // FORGOT PASSWORD CONFIRMATION VIEW
        // ====================================
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        // =========================
        // RESET PASSWORD VIEW
        // =========================
        public IActionResult ResetPassword(string token, string email)
        {
            if (token == null || email == null)
                return BadRequest();

            return View(new ResetPasswordViewModel
            {
                Token = token,
                Email = email
            });
        }

        // =========================
        // POST: RESET PASSWORD
        // =========================
        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
                return RedirectToAction("ResetPasswordConfirmation");

            var result = await _userManager.ResetPasswordAsync(
                user, model.Token, model.Password);

            if (result.Succeeded)
                return RedirectToAction("ResetPasswordConfirmation");

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }

        // =========================
        // RESET PASSWORD CONFIRMATION VIEW
        // =========================
        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }

    }
}