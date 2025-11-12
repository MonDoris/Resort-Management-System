using LuxuryResort.Models;
using LuxuryResort.Services;
using Microsoft.AspNetCore.Identity;
using LuxuryResort.Areas.Identity.Data;
using Microsoft.AspNetCore.Mvc;

namespace LuxuryResort.Controllers
{
    public class ForgotPasswordController : Controller
    {
        private readonly UserManager<LuxuryResortUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly ILogger<ForgotPasswordController> _logger;

        // Lưu trữ OTP tạm thời trong memory (đơn giản)
        private static readonly Dictionary<string, (string Otp, DateTime ExpiryTime)> _otpStorage = new();

        public ForgotPasswordController(
            UserManager<LuxuryResortUser> userManager,
            IEmailService emailService,
            ILogger<ForgotPasswordController> logger)
        {
            _userManager = userManager;
            _emailService = emailService;
            _logger = logger;
        }

        // GET: ForgotPassword
        public IActionResult Index()
        {
            return View();
        }

        // POST: ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Email này không tồn tại trong hệ thống. Vui lòng kiểm tra lại email hoặc đăng ký tài khoản mới.");
                return View(model);
            }

            // Tạo OTP mới
            var otp = GenerateOtp();
            var expiryTime = DateTime.UtcNow.AddMinutes(5);
            
            // Lưu OTP vào memory
            _otpStorage[model.Email.ToLower()] = (otp, expiryTime);

            // Gửi email OTP
            var emailSent = await _emailService.SendOtpEmailAsync(model.Email, otp);
            
            if (emailSent)
            {
                TempData["SuccessMessage"] = "Mã OTP đã được gửi đến email của bạn. Vui lòng kiểm tra hộp thư.";
                TempData["Email"] = model.Email; // Lưu email để chuyển trang
                return RedirectToAction(nameof(VerifyOtp));
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Không thể gửi email. Vui lòng thử lại sau.");
                return View(model);
            }
        }

        // GET: ForgotPassword/VerifyOtp
        public IActionResult VerifyOtp()
        {
            var email = TempData["Email"]?.ToString();
            if (string.IsNullOrEmpty(email))
            {
                TempData["ErrorMessage"] = "Bạn cần gửi mã OTP trước khi xác thực.";
                return RedirectToAction(nameof(Index));
            }

            var model = new VerifyOtpViewModel { Email = email };
            
            // Debug: Hiển thị OTP hiện tại
            if (_otpStorage.TryGetValue(email.ToLower(), out var otpData))
            {
                ViewBag.DebugOtp = otpData.Otp;
            }
            
            return View(model);
        }

        // POST: ForgotPassword/VerifyOtp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyOtp(VerifyOtpViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Kiểm tra OTP
            if (_otpStorage.TryGetValue(model.Email.ToLower(), out var otpData))
            {
                if (DateTime.UtcNow <= otpData.ExpiryTime && otpData.Otp == model.Otp)
                {
                    // OTP hợp lệ
                    _otpStorage.Remove(model.Email.ToLower()); // Xóa OTP sau khi xác thực
                    
                    TempData["SuccessMessage"] = "Mã OTP hợp lệ. Vui lòng đặt mật khẩu mới.";
                    TempData["VerifiedEmail"] = model.Email;
                    
                    return RedirectToAction(nameof(ResetPassword));
                }
            }

            // OTP không hợp lệ hoặc hết hạn
            ModelState.AddModelError(string.Empty, "Mã OTP không đúng hoặc đã hết hạn (5 phút). Vui lòng gửi lại mã mới.");
            
            // Giữ lại debug info
            if (_otpStorage.TryGetValue(model.Email.ToLower(), out var currentOtpData))
            {
                ViewBag.DebugOtp = currentOtpData.Otp;
            }
            
            return View(model);
        }

        // GET: ForgotPassword/ResetPassword
        public IActionResult ResetPassword()
        {
            var email = TempData["VerifiedEmail"]?.ToString();
            if (string.IsNullOrEmpty(email))
            {
                TempData["ErrorMessage"] = "Bạn cần xác thực OTP trước khi đặt lại mật khẩu.";
                return RedirectToAction(nameof(Index));
            }

            var model = new ResetPasswordViewModel { Email = email };
            return View(model);
        }

        // POST: ForgotPassword/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Tài khoản không tồn tại.");
                return View(model);
            }

            // Đặt lại mật khẩu
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Mật khẩu đã được đặt lại thành công. Bạn có thể đăng nhập với mật khẩu mới.";
                return RedirectToAction("LoginUser", "Home");
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }
        }

        // Helper method để tạo OTP
        private string GenerateOtp()
        {
            var random = new Random();
            return random.Next(100000, 999999).ToString();
        }
    }
}