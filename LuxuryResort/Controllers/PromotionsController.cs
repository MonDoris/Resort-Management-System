using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using LuxuryResort.Areas.Identity.Data;
using LuxuryResort.Data;
using LuxuryResort.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LuxuryResort.Controllers
{
    [Authorize]
    public class PromotionsController : Controller
    {
        private readonly LuxuryResortContext _context;
        private readonly Microsoft.AspNetCore.Identity.UserManager<LuxuryResortUser> _userManager;

        public PromotionsController(LuxuryResortContext context, Microsoft.AspNetCore.Identity.UserManager<LuxuryResortUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public class ValidateCodeRequest
        {
            public string Category { get; set; }
            public string Code { get; set; }
            public decimal Subtotal { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> Validate([FromBody] ValidateCodeRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Category))
            {
                return Json(new { success = false, message = "Thiếu dữ liệu." });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, message = "Bạn cần đăng nhập." });
            }

            var code = request.Code.Trim().ToUpperInvariant();
            var cat = request.Category.Trim().ToLowerInvariant();

            var promo = await _context.PromotionCodes
                .Where(p => p.UserId == user.Id && p.Code.ToUpper() == code && p.Category == cat && !p.IsRedeemed)
                .FirstOrDefaultAsync();

            if (promo == null)
            {
                return Json(new { success = false, message = "Mã không hợp lệ." });
            }
            if (promo.ExpiresAt.HasValue && promo.ExpiresAt.Value < DateTime.UtcNow)
            {
                return Json(new { success = false, message = "Mã đã hết hạn." });
            }

            decimal discount = 0m;
            if (promo.DiscountType == "percent")
            {
                discount = Math.Round(request.Subtotal * (promo.Value / 100m), 0);
            }
            else if (promo.DiscountType == "amount")
            {
                discount = Math.Min(promo.Value, request.Subtotal);
            }

            return Json(new { success = true, discount });
        }

        [HttpGet]
        public IActionResult WelcomeWheelOptions()
        {
            var options = new[]
            {
                new { label = "Giảm 10% đặt phòng", category = "booking", discountType = "percent", value = 10 },
                new { label = "Giảm 15% Spa", category = "spa", discountType = "percent", value = 15 },
                new { label = "Giảm 100K Nhà hàng", category = "restaurant", discountType = "amount", value = 100000 },
                new { label = "Giảm 5% đặt phòng", category = "booking", discountType = "percent", value = 5 },
                new { label = "Giảm 50K Spa", category = "spa", discountType = "amount", value = 50000 },
                new { label = "Giảm 10% Nhà hàng", category = "restaurant", discountType = "percent", value = 10 }
            };
            return Json(new { success = true, options });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SpinWelcomeWheel()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            if (user.HasSpunWelcomeWheel)
            {
                return Json(new { success = false, message = "Bạn đã quay vòng may mắn rồi." });
            }

            var rng = new Random();
            var prizes = new[]
            {
                new { label = "Giảm 10% đặt phòng", category = "booking", discountType = "percent", value = 10m },
                new { label = "Giảm 15% Spa", category = "spa", discountType = "percent", value = 15m },
                new { label = "Giảm 100K Nhà hàng", category = "restaurant", discountType = "amount", value = 100000m },
                new { label = "Giảm 5% đặt phòng", category = "booking", discountType = "percent", value = 5m },
                new { label = "Giảm 50K Spa", category = "spa", discountType = "amount", value = 50000m },
                new { label = "Giảm 10% Nhà hàng", category = "restaurant", discountType = "percent", value = 10m }
            };

            var prize = prizes[rng.Next(prizes.Length)];

            string code = GenerateCode(prize.category);

            var promo = new PromotionCode
            {
                Code = code,
                Category = prize.category,
                DiscountType = prize.discountType,
                Value = prize.value,
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(14)
            };

            _context.PromotionCodes.Add(promo);
            user.HasSpunWelcomeWheel = true;
            await _context.SaveChangesAsync();

            return Json(new { success = true, prize = prize.label, code, category = prize.category, discountType = prize.discountType, value = prize.value, expiresAt = promo.ExpiresAt });
        }

        private static string GenerateCode(string category)
        {
            var prefix = category switch
            {
                "booking" => "BK",
                "spa" => "SP",
                "restaurant" => "RS",
                _ => "PR"
            };
            var random = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            return $"{prefix}-{random}";
        }

        [HttpGet]
        public async Task<IActionResult> GetMyCoupons(string category)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, message = "Bạn cần đăng nhập." });
            }

            var query = _context.PromotionCodes
                .Where(p => p.UserId == user.Id && !p.IsRedeemed);

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(p => p.Category.ToLower() == category.ToLower());
            }

            var coupons = await query
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new
                {
                    id = p.Id,
                    code = p.Code,
                    category = p.Category,
                    discountType = p.DiscountType,
                    value = p.Value,
                    expiresAt = p.ExpiresAt,
                    isExpired = p.ExpiresAt.HasValue && p.ExpiresAt.Value < DateTime.UtcNow
                })
                .ToListAsync();

            return Json(new { success = true, coupons });
        }
    }
}


