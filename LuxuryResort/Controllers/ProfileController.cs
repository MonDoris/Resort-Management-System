using LuxuryResort.Areas.Identity.Data;
using LuxuryResort.Data;
using LuxuryResort.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static LuxuryResort.Models.MembershipHelper;

namespace LuxuryResort.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<LuxuryResortUser> _userManager;
        private readonly LuxuryResortContext _context;

        public ProfileController(UserManager<LuxuryResortUser> userManager, LuxuryResortContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        // GET: Profile
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            // Lấy lịch sử đặt phòng của khách hàng
            var bookings = await _context.Bookings
                .Include(b => b.RoomInstance)
                .Where(b => b.UserId == user.Id)
                .OrderByDescending(b => b.CheckInDate)
                .ToListAsync();

            // Lấy thống kê đơn giản
            var totalBookings = bookings.Count;
            var totalNights = bookings.Sum(b => (b.CheckOutDate - b.CheckInDate).Days);
            var totalSpent = bookings.Sum(b => b.TotalAmount);

            // Tính toán hạng thành viên
            var membershipTier = MembershipHelper.GetMembershipTier(totalSpent);
            var amountToNextTier = MembershipHelper.GetAmountToNextTier(totalSpent, membershipTier);
            var nextTierName = MembershipHelper.GetNextTierName(membershipTier);
            var progressPercentage = MembershipHelper.GetProgressPercentage(totalSpent, membershipTier);
            var currentTierThreshold = MembershipHelper.GetCurrentTierThreshold(membershipTier);
            var nextTierThreshold = MembershipHelper.GetNextTierThreshold(membershipTier);

            // Kiểm tra nếu user lên hạng mới và tạo coupon tự động
            MembershipTier? previousTier = null;
            if (!string.IsNullOrEmpty(user.CurrentMembershipTier) && Enum.TryParse<MembershipTier>(user.CurrentMembershipTier, out var parsed))
            {
                previousTier = parsed;
            }

            // Nếu user lên hạng mới (từ hạng thấp lên hạng cao hơn)
            if (previousTier.HasValue && membershipTier > previousTier.Value && membershipTier != MembershipTier.None)
            {
                var (category, discountType, value) = MembershipHelper.GetTierUpgradeCoupon(membershipTier);
                if (!string.IsNullOrEmpty(category) && value > 0)
                {
                    var couponCode = MembershipHelper.GenerateTierUpgradeCode(membershipTier, user.Id);
                    
                    var promotionCode = new PromotionCode
                    {
                        Code = couponCode,
                        Category = category,
                        DiscountType = discountType,
                        Value = value,
                        UserId = user.Id,
                        CreatedAt = DateTime.UtcNow,
                        ExpiresAt = DateTime.UtcNow.AddMonths(3) // Coupon có hiệu lực 3 tháng
                    };

                    _context.PromotionCodes.Add(promotionCode);
                    TempData["TierUpgradeMessage"] = $"Chúc mừng! Bạn đã lên {MembershipHelper.GetTierName(membershipTier)}. Mã giảm giá {couponCode} đã được thêm vào tài khoản của bạn!";
                    TempData["NewCouponCode"] = couponCode;
                }
            }

            // Cập nhật hạng hiện tại của user
            user.CurrentMembershipTier = membershipTier.ToString();
            await _context.SaveChangesAsync();

            var profileViewModel = new ProfileViewModel
            {
                User = user,
                Bookings = bookings,
                TotalBookings = totalBookings,
                TotalNights = totalNights,
                TotalSpent = totalSpent,
                MembershipTier = membershipTier,
                MembershipTierName = MembershipHelper.GetTierName(membershipTier),
                MembershipTierIcon = MembershipHelper.GetTierIcon(membershipTier),
                MembershipTierCssClass = MembershipHelper.GetTierCssClass(membershipTier),
                AmountToNextTier = amountToNextTier,
                NextTierName = nextTierName,
                ProgressPercentage = progressPercentage,
                CurrentTierThreshold = currentTierThreshold,
                NextTierThreshold = nextTierThreshold
            };

            return View(profileViewModel);
        }

        // GET: Profile/Edit
        public async Task<IActionResult> Edit()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            var editViewModel = new ProfileEditViewModel
            {
                Id = user.Id,
                FullName = user.FullName ?? "",
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber,
                DateOfBirth = user.DateOfBirth,
                Address = user.Address,
                Nationality = user.Nationality,
                PassportNumber = user.PassportNumber
            };

            return View(editViewModel);
        }

        // POST: Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfileEditViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            // Cập nhật thông tin người dùng
            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;
            user.DateOfBirth = model.DateOfBirth;
            user.Address = model.Address;
            user.Nationality = model.Nationality;
            user.PassportNumber = model.PassportNumber;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Thông tin cá nhân đã được cập nhật thành công!";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // GET: Profile/BookingHistory
        public async Task<IActionResult> BookingHistory()
        {
            var userId = _userManager.GetUserId(User);
            var allBookings = await _context.Bookings
                                            .Include(b => b.RoomInstance).ThenInclude(ri => ri.Room)
                                            .Where(b => b.UserId == userId)
                                            .OrderByDescending(b => b.CheckInDate) // Sắp xếp theo ngày mới nhất
                                            .ToListAsync();

            // Trả về trực tiếp danh sách, không cần ViewModel
            return View(allBookings);
        }

        // GET: Profile/Preferences
        public async Task<IActionResult> Preferences()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            var preferencesViewModel = new PreferencesViewModel
            {
                UserId = user.Id,
                PreferredRoomType = user.PreferredRoomType,
                SpecialRequests = user.SpecialRequests,
                MarketingConsent = user.MarketingConsent,
                NewsletterSubscription = user.NewsletterSubscription
            };

            return View(preferencesViewModel);
        }

        // POST: Profile/Preferences
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Preferences(PreferencesViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            // Cập nhật preferences
            user.PreferredRoomType = model.PreferredRoomType;
            user.SpecialRequests = model.SpecialRequests;
            user.MarketingConsent = model.MarketingConsent;
            user.NewsletterSubscription = model.NewsletterSubscription;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Tùy chọn cá nhân đã được cập nhật thành công!";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // GET: Profile/MyCoupons
        public async Task<IActionResult> MyCoupons(string category = null, string returnUrl = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            var query = _context.PromotionCodes
                .Where(p => p.UserId == user.Id && !p.IsRedeemed);

            // Filter by category if provided
            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(p => p.Category.ToLower() == category.ToLower());
            }

            var coupons = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            ViewBag.Category = category;
            ViewBag.ReturnUrl = returnUrl;
            ViewBag.CategoryName = category?.ToLower() switch
            {
                "booking" => "Đặt phòng",
                "spa" => "Spa",
                "restaurant" => "Nhà hàng",
                _ => null
            };

            return View(coupons);
        }

        // POST: Profile/ApplyCoupon
        [HttpPost]
        public IActionResult ApplyCoupon(string code, string returnUrl)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return Json(new { success = false, message = "Mã không hợp lệ." });
            }
            
            if (!string.IsNullOrWhiteSpace(returnUrl))
            {
                return Redirect(returnUrl + (returnUrl.Contains("?") ? "&" : "?") + "coupon=" + code);
            }

            return Json(new { success = true, code, returnUrl });
        }
    }
}
