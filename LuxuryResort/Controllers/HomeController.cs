using System.Diagnostics;
using LuxuryResort.Data;
using LuxuryResort.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using LuxuryResort.Areas.Identity.Data;
using Microsoft.AspNetCore.Authentication;
using System.Collections.Concurrent;

namespace LuxuryResort.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly LuxuryResortContext _context;
        private readonly SignInManager<LuxuryResortUser> _signInManager;
        private readonly UserManager<LuxuryResortUser> _userManager;
        private readonly LuxuryResort.Services.IEmailService _emailService;
        
        public HomeController(ILogger<HomeController> logger, LuxuryResortContext context, 
            SignInManager<LuxuryResortUser> signInManager, UserManager<LuxuryResortUser> userManager,
            LuxuryResort.Services.IEmailService emailService)
        {
            _logger = logger;
            _context = context;
            _signInManager = signInManager;
            _userManager = userManager;
            _emailService = emailService;
        }

                  // Dictionary giá các hoạt động biển (giá mỗi người)
          private static readonly Dictionary<string, decimal> ActivityPrices = new Dictionary<string, decimal>
          {
              { "Kayak đôi", 500000 },
              { "SUP", 450000 },
              { "Snorkeling", 600000 },
              { "Lặn ống thở", 600000 },
              { "Jet Ski", 800000 },
              { "Mô tô nước (Jet Ski)", 800000 },
              { "Parasailing", 1200000 },
              { "Dù lượn", 1200000 },
              { "Dù lượn trên biển (Parasailing)", 1200000 },
              { "Banana Boat", 400000 },
              { "Discover Scuba", 1500000 },
              { "Thử lặn bình khí", 1500000 },
              { "Catamaran", 900000 },
              { "Sailing Catamaran", 900000 },
              { "Fishing Trip", 2000000 }
          };

          // In-memory store for pending reservations and OTPs (expire after 10 minutes)
          private static readonly ConcurrentDictionary<string, PendingReservation> PendingReservations = new();
          private static readonly ConcurrentDictionary<string, PendingWaterActivityReservation> PendingWaterActivityReservations = new();

        private class PendingReservation
        {
            public ReservationRequest Request { get; set; } = new ReservationRequest();
            public string Otp { get; set; } = string.Empty;
            public DateTime ExpiresAt { get; set; }
        }

        private class PendingWaterActivityReservation
        {
            public WaterActivityRequest Request { get; set; } = new WaterActivityRequest();
            public string Otp { get; set; } = string.Empty;
            public DateTime ExpiresAt { get; set; }
        }

        public async Task<IActionResult> Index()
        {
            // Lấy danh sách tất cả các phòng từ database
            var allRooms = await _context.Rooms.OrderBy(r => r.PricePerNight).ToListAsync();

            // Gửi danh sách phòng đến View
            return View(allRooms);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult TimHieuThem()
        {
            return View();
        }

        public IActionResult Dining()
        {
            return View();
        }

        public IActionResult Menu(string restaurant)
        {
            var menuViewModel = GetMenuData(restaurant);
            
            if (menuViewModel == null)
            {
                return NotFound();
            }
            
            return View(menuViewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartReservation([FromBody] ReservationRequest request)
        {
            try
            {
                // Validation
                if (string.IsNullOrWhiteSpace(request.CustomerName) ||
                    string.IsNullOrWhiteSpace(request.CustomerEmail) ||
                    string.IsNullOrWhiteSpace(request.CustomerPhone) ||
                    string.IsNullOrWhiteSpace(request.RestaurantName) ||
                    !request.GuestCount.HasValue ||
                    !request.ReservationDate.HasValue ||
                    string.IsNullOrWhiteSpace(request.ReservationTime))
                {
                    return Json(new { success = false, message = "Vui lòng điền đầy đủ thông tin bắt buộc." });
                }

                // Validate date
                if (request.ReservationDate.Value < DateTime.Today)
                {
                    return Json(new { success = false, message = "Ngày đặt không được trong quá khứ." });
                }

                // Validate email
                if (!System.Text.RegularExpressions.Regex.IsMatch(request.CustomerEmail, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                {
                    return Json(new { success = false, message = "Email không hợp lệ." });
                }

                // Create OTP and pending token
                var token = Guid.NewGuid().ToString("N");
                var rnd = new Random();
                var otp = rnd.Next(100000, 999999).ToString();
                var pending = new PendingReservation
                {
                    Request = request,
                    Otp = otp,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(10)
                };
                PendingReservations[token] = pending;

                // Send OTP via email
                var sent = _emailService != null && await _emailService.SendOtpEmailAsync(request.CustomerEmail, otp);
                if (!sent)
                {
                    _logger.LogWarning("Failed to send OTP email to {Email}. Falling back to preview.", request.CustomerEmail);
                }
                _logger.LogInformation("OTP for reservation token {Token}: {Otp}", token, otp);

                return Json(new {
                    success = true,
                    message = "Mã OTP đã được gửi. Vui lòng kiểm tra email/SMS để xác nhận.",
                    token,
                    // Expose preview in dev to simplify testing
                    otpPreview = sent ? null : otp
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại sau." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyReservation([FromBody] VerifyOtpRequest payload)
        {
            try
            {
                string token = payload?.Token;
                string otp = payload?.Otp;
                if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(otp))
                {
                    return Json(new { success = false, message = "Thiếu token hoặc OTP." });
                }

                if (!PendingReservations.TryGetValue(token, out var pending))
                {
                    return Json(new { success = false, message = "Phiên xác nhận không hợp lệ hoặc đã hết hạn." });
                }

                if (DateTime.UtcNow > pending.ExpiresAt)
                {
                    PendingReservations.TryRemove(token, out _);
                    return Json(new { success = false, message = "OTP đã hết hạn. Vui lòng gửi lại yêu cầu đặt chỗ." });
                }

                if (!string.Equals(otp, pending.Otp, StringComparison.Ordinal))
                {
                    return Json(new { success = false, message = "OTP không đúng. Vui lòng thử lại." });
                }

                var req = pending.Request;
                string detailsTreatment = string.IsNullOrWhiteSpace(req.ItemName) ? "" : $"Loại liệu pháp: {req.ItemName}";
                string detailsPrice = req.Amount.HasValue ? $"Tổng: {req.Amount.Value:N0} VNĐ" : "";
                string detailsMethod = !string.IsNullOrWhiteSpace(req.PaymentMethod) ? $"Thanh toán: {req.PaymentMethod}" : "";
                string detailsDiscount = string.IsNullOrWhiteSpace(req.DiscountCode) ? "" : $"Mã giảm: {req.DiscountCode}";
                string detailsNote = string.IsNullOrWhiteSpace(req.SpecialRequests) ? "" : req.SpecialRequests!;
                var parts = new[] { detailsTreatment, detailsPrice, detailsMethod, detailsDiscount, detailsNote }.Where(s => !string.IsNullOrWhiteSpace(s));
                var special = string.Join(" | ", parts);

                var reservation = new RestaurantReservation
                {
                    RestaurantName = req.RestaurantName,
                    CustomerName = req.CustomerName,
                    CustomerEmail = req.CustomerEmail,
                    CustomerPhone = req.CustomerPhone,
                    GuestCount = req.GuestCount!.Value,
                    ReservationDate = req.ReservationDate!.Value,
                    ReservationTime = req.ReservationTime,
                    SpecialRequests = special,
                    PartyType = req.PartyType,
                    Status = "Pending",
                    CreatedAt = DateTime.Now
                };

                _context.RestaurantReservations.Add(reservation);
                await _context.SaveChangesAsync();

                // Gửi email xác nhận đặt chỗ (fire and forget)
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await _emailService.SendRestaurantReservationConfirmationEmailAsync(reservation);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to send restaurant reservation confirmation email for reservation {reservation.Id}");
                    }
                });

                PendingReservations.TryRemove(token, out _);

                return Json(new { success = true, message = "Đặt chỗ thành công! Email xác nhận đã được gửi đến bạn.", reservationId = reservation.Id });
            }
            catch
            {
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại sau." });
            }
        }

        private MenuViewModel? GetMenuData(string restaurant)
        {
            switch (restaurant?.ToLower())
            {
                case "the-moon":
                case "themoon":
                    var theMoonMenu = new MenuViewModel
                    {
                        RestaurantName = "The Moon",
                        RestaurantType = "FINE DINING",
                        RestaurantDescription = "Thưởng thức những tuyệt tác ẩm thực Âu - Á đương đại trong một không gian sang trọng và ấm cúng.",
                        RestaurantImage = "https://images.pexels.com/photos/941861/pexels-photo-941861.jpeg",
                        WeeklySpecials = new List<MenuItem>
                        {
                            new MenuItem { Name = "Beef Wellington", Description = "Thịt bò wagyu A5, sốt nấm truffle, khoai tây nghiền kiểu Pháp - Món đặc biệt của bếp trưởng", Price = 2200000, ImageUrl = "https://images.pexels.com/photos/699953/pexels-photo-699953.jpeg", IsSpecial = true },
                            new MenuItem { Name = "Tôm Hùm Nướng Phô Mai", Description = "Tôm hùm tươi nướng với phô mai brie và thảo mộc - Tươi ngon mỗi ngày", Price = 420000, ImageUrl = "https://images.pexels.com/photos/725997/pexels-photo-725997.jpeg", IsSpecial = true },
                            new MenuItem { Name = "Tiramisu Cổ Điển", Description = "Tiramisu truyền thống Ý với cà phê espresso - Món tráng miệng đặc biệt", Price = 180000, ImageUrl = "https://images.pexels.com/photos/1071882/pexels-photo-1071882.jpeg", IsSpecial = true }
                        },
                        Categories = new List<MenuCategory>
                        {
                            new MenuCategory
                            {
                                Name = "Khai Vị",
                                Icon = "fas fa-salad",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Bánh Mì Nướng Tỏi & Pate", Description = "Bánh mì artisanal nướng giòn với pate đặc biệt và tỏi thơm lừng", Price = 150000, ImageUrl = "https://images.pexels.com/photos/2097090/pexels-photo-2097090.jpeg" },
                                    new MenuItem { Name = "Salad Cá Ngừ Tươi", Description = "Cá ngừ đại dương tươi sống, rau củ organic với sốt mè rang", Price = 280000, ImageUrl = "https://images.pexels.com/photos/1640777/pexels-photo-1640777.jpeg" },
                                    new MenuItem { Name = "Tôm Hùm Nướng Phô Mai", Description = "Tôm hùm tươi nướng với phô mai brie và thảo mộc", Price = 420000, ImageUrl = "https://images.pexels.com/photos/725997/pexels-photo-725997.jpeg", IsSpecial = true }
                                }
                            },
                            new MenuCategory
                            {
                                Name = "Món Chính",
                                Icon = "fas fa-drumstick-bite",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Beef Wellington", Description = "Thịt bò wagyu A5, sốt nấm truffle, khoai tây nghiền kiểu Pháp", Price = 2200000, ImageUrl = "https://images.pexels.com/photos/699953/pexels-photo-699953.jpeg", IsSpecial = true },
                                    new MenuItem { Name = "Cá Hồi Nướng Da Giòn", Description = "Cá hồi Đại Tây Dương, sốt chanh dây, rau củ nướng", Price = 680000, ImageUrl = "https://images.pexels.com/photos/3298637/pexels-photo-3298637.jpeg" },
                                    new MenuItem { Name = "Gà Nướng Rượu Vang", Description = "Gà Bresse nướng với rượu vang đỏ, rau củ theo mùa", Price = 520000, ImageUrl = "https://images.pexels.com/photos/1123250/pexels-photo-1123250.jpeg" },
                                    new MenuItem { Name = "Tôm Hùm Lò Nướng", Description = "Tôm hùm Maine, sốt beurre blanc, rau củ hấp", Price = 1800000, ImageUrl = "https://images.pexels.com/photos/1279330/pexels-photo-1279330.jpeg" }
                                }
                            },
                            new MenuCategory
                            {
                                Name = "Tráng Miệng",
                                Icon = "fas fa-ice-cream",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Tiramisu Cổ Điển", Description = "Tiramisu truyền thống Ý với cà phê espresso", Price = 180000, ImageUrl = "https://images.pexels.com/photos/1071882/pexels-photo-1071882.jpeg", IsSpecial = true },
                                    new MenuItem { Name = "Chocolate Lava Cake", Description = "Bánh sô-cô-la nóng chảy, kem vani Madagascar", Price = 220000, ImageUrl = "https://images.pexels.com/photos/1300975/pexels-photo-1300975.jpeg" },
                                    new MenuItem { Name = "Trái Cây Tươi Theo Mùa", Description = "Chọn lọc trái cây tươi ngon nhất theo mùa", Price = 150000, ImageUrl = "https://images.pexels.com/photos/1132558/pexels-photo-1132558.jpeg" }
                                }
                            },
                            new MenuCategory
                            {
                                Name = "Đồ Uống",
                                Icon = "fas fa-wine-glass",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Rượu Vang Đỏ", Description = "Château Margaux 2015 - Bordeaux, Pháp", Price = 8500000, ImageUrl = "https://images.pexels.com/photos/340996/pexels-photo-340996.jpeg" },
                                    new MenuItem { Name = "Rượu Vang Trắng", Description = "Dom Pérignon 2012 - Champagne, Pháp", Price = 12000000, ImageUrl = "https://images.pexels.com/photos/50593/wine-wine-bottle-bottle-drink-50593.jpeg" },
                                    new MenuItem { Name = "Cocktail Signature", Description = "Cocktail độc quyền của The Moon", Price = 350000, ImageUrl = "https://images.pexels.com/photos/5946962/pexels-photo-5946962.jpeg" },
                                    new MenuItem { Name = "Cà Phê Espresso", Description = "Cà phê espresso Ý nguyên chất", Price = 120000, ImageUrl = "https://images.pexels.com/photos/302899/pexels-photo-302899.jpeg" }
                                }
                            }
                        }
                    };
                    return theMoonMenu;
                
                case "the-shore":
                case "theshore":
                    var theShoreMenu = new MenuViewModel
                    {
                        RestaurantName = "The Shore",
                        RestaurantType = "BEACHFRONT RESTAURANT",
                        RestaurantDescription = "Tận hưởng hương vị biển cả đích thực với những món hải sản tươi sống được đánh bắt ngay tại địa phương.",
                        RestaurantImage = "https://images.pexels.com/photos/67468/pexels-photo-67468.jpeg",
                        WeeklySpecials = new List<MenuItem>
                        {
                            new MenuItem { Name = "Cua Hoàng Đế", Description = "Cua hoàng đế Alaska, thịt ngọt đậm đà - Đặc biệt tuần này", Price = 1800000, ImageUrl = "https://images.pexels.com/photos/725997/pexels-photo-725997.jpeg", IsSpecial = true },
                            new MenuItem { Name = "Tôm Hùm Nướng Muối Ớt", Description = "Tôm hùm tươi nướng than hoa, muối ớt xanh - Tươi ngon mỗi ngày", Price = 680000, ImageUrl = "https://images.pexels.com/photos/1279330/pexels-photo-1279330.jpeg", IsSpecial = true },
                            new MenuItem { Name = "Sashimi Tổng Hợp", Description = "Cá ngừ, cá hồi, cá mú tươi sống - Đặc biệt trong tuần", Price = 450000, ImageUrl = "https://images.pexels.com/photos/3298637/pexels-photo-3298637.jpeg", IsSpecial = true }
                        },
                        Categories = new List<MenuCategory>
                        {
                            new MenuCategory
                            {
                                Name = "Hải Sản Tươi Sống",
                                Icon = "fas fa-fish",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Tôm Hùm Bông", Description = "Tôm hùm bông tươi sống, chế biến theo yêu cầu (theo kg)", Price = 1200000, ImageUrl = "https://images.pexels.com/photos/725997/pexels-photo-725997.jpeg" },
                                    new MenuItem { Name = "Cua Hoàng Đế", Description = "Cua hoàng đế Alaska, thịt ngọt đậm đà (theo kg)", Price = 1800000, ImageUrl = "https://images.pexels.com/photos/725997/pexels-photo-725997.jpeg", IsSpecial = true },
                                    new MenuItem { Name = "Sashimi Tổng Hợp", Description = "Cá ngừ, cá hồi, cá mú tươi sống, wasabi, gừng ngâm", Price = 450000, ImageUrl = "https://images.pexels.com/photos/3298637/pexels-photo-3298637.jpeg", IsSpecial = true },
                                    new MenuItem { Name = "Hào Sống", Description = "Hào tươi sống, chanh tươi, sốt cocktail", Price = 85000, ImageUrl = "https://images.pexels.com/photos/1640777/pexels-photo-1640777.jpeg" }
                                }
                            },
                            new MenuCategory
                            {
                                Name = "Hải Sản Nướng",
                                Icon = "fas fa-fire",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Tôm Hùm Nướng Muối Ớt", Description = "Tôm hùm tươi nướng than hoa, muối ớt xanh", Price = 680000, ImageUrl = "https://images.pexels.com/photos/1279330/pexels-photo-1279330.jpeg", IsSpecial = true },
                                    new MenuItem { Name = "Cá Mú Nướng Giấy Bạc", Description = "Cá mú tươi, nướng trong giấy bạc với gừng, sả", Price = 380000, ImageUrl = "https://images.pexels.com/photos/3298637/pexels-photo-3298637.jpeg" },
                                    new MenuItem { Name = "Mực Nướng Sa Tế", Description = "Mực tươi nướng sa tế thơm cay", Price = 280000, ImageUrl = "https://images.pexels.com/photos/1640777/pexels-photo-1640777.jpeg" },
                                    new MenuItem { Name = "Ghẹ Nướng", Description = "Ghẹ xanh tươi nướng than hoa", Price = 320000, ImageUrl = "https://images.pexels.com/photos/725997/pexels-photo-725997.jpeg" }
                                }
                            },
                            new MenuCategory
                            {
                                Name = "Hải Sản Hấp & Luộc",
                                Icon = "fas fa-utensils",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Tôm Hấp Bia", Description = "Tôm sú tươi hấp bia, gừng, sả", Price = 320000, ImageUrl = "https://images.pexels.com/photos/1123250/pexels-photo-1123250.jpeg" },
                                    new MenuItem { Name = "Cua Hấp Nước Dừa", Description = "Cua biển tươi hấp nước dừa xiêm", Price = 450000, ImageUrl = "https://images.pexels.com/photos/725997/pexels-photo-725997.jpeg" },
                                    new MenuItem { Name = "Nghêu Hấp Xả Ớt", Description = "Nghêu tươi hấp sả, ớt xanh", Price = 180000, ImageUrl = "https://images.pexels.com/photos/1640777/pexels-photo-1640777.jpeg" },
                                    new MenuItem { Name = "Ốc Hương Luộc", Description = "Ốc hương tươi luộc, chấm muối tiêu chanh", Price = 280000, ImageUrl = "https://images.pexels.com/photos/2097090/pexels-photo-2097090.jpeg" }
                                }
                            },
                            new MenuCategory
                            {
                                Name = "Hải Sản Chiên & Xào",
                                Icon = "fas fa-seedling",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Tôm Chiên Bột Giòn", Description = "Tôm tươi chiên bột tempura, sốt chua ngọt", Price = 350000, ImageUrl = "https://images.pexels.com/photos/699953/pexels-photo-699953.jpeg" },
                                    new MenuItem { Name = "Mực Xào Sả Ớt", Description = "Mực tươi xào sả ớt thơm cay", Price = 320000, ImageUrl = "https://images.pexels.com/photos/1640777/pexels-photo-1640777.jpeg" },
                                    new MenuItem { Name = "Cá Kho Tộ", Description = "Cá mú kho tộ với nước dừa, tiêu xanh", Price = 380000, ImageUrl = "https://images.pexels.com/photos/3298637/pexels-photo-3298637.jpeg" }
                                }
                            },
                            new MenuCategory
                            {
                                Name = "Đồ Uống",
                                Icon = "fas fa-cocktail",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Bia Tươi", Description = "Heineken, Tiger, 333", Price = 85000, ImageUrl = "https://images.pexels.com/photos/340996/pexels-photo-340996.jpeg" },
                                    new MenuItem { Name = "Nước Dừa Tươi", Description = "Dừa xiêm tươi, đá", Price = 65000, ImageUrl = "https://images.pexels.com/photos/1132558/pexels-photo-1132558.jpeg" },
                                    new MenuItem { Name = "Nước Ngọt", Description = "Coca Cola, Pepsi, 7Up", Price = 45000, ImageUrl = "https://images.pexels.com/photos/50593/wine-wine-bottle-bottle-drink-50593.jpeg" }
                                }
                            }
                        }
                    };
                    return theShoreMenu;
                
                case "the-manchester":
                case "themanchester":
                    return new MenuViewModel
                    {
                        RestaurantName = "The Manchester",
                        RestaurantType = "ROOFTOP BAR",
                        RestaurantDescription = "Nằm trên tầng thượng của resort, The Manchester là nơi ngắm hoàng hôn đẹp nhất Vịnh Cam Ranh.",
                        RestaurantImage = "~/lib/Bar.png",
                        Categories = new List<MenuCategory>
                        {
                            new MenuCategory
                            {
                                Name = "Cocktail Signature",
                                Icon = "fas fa-cocktail",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Manchester Sunset", Description = "Rum, nước ép dứa, nước cốt chanh, siro grenadine", Price = 280000 },
                                    new MenuItem { Name = "Moonlight Symphony", Description = "Gin, liqueur elderflower, nước ép cranberry, lá bạc hà", Price = 320000 },
                                    new MenuItem { Name = "Golden Ocean", Description = "Vodka, nước ép cam, triple sec, angostura bitters", Price = 300000 },
                                    new MenuItem { Name = "Tropical Breeze", Description = "Tequila, nước dừa, nước ép xoài, cơm dừa tươi", Price = 350000 }
                                }
                            },
                            new MenuCategory
                            {
                                Name = "Rượu Vang",
                                Icon = "fas fa-wine-glass",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Champagne Dom Pérignon", Description = "Dom Pérignon 2012 - Champagne, Pháp", Price = 12000000 },
                                    new MenuItem { Name = "Chardonnay", Description = "Château Montelena Chardonnay 2019 - California", Price = 2800000 },
                                    new MenuItem { Name = "Sauvignon Blanc", Description = "Cloudy Bay Sauvignon Blanc 2021 - New Zealand", Price = 1800000 },
                                    new MenuItem { Name = "Cabernet Sauvignon", Description = "Opus One 2018 - Napa Valley, California", Price = 15000000 }
                                }
                            },
                            new MenuCategory
                            {
                                Name = "Rượu Mạnh",
                                Icon = "fas fa-wine-bottle",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Whisky Macallan", Description = "The Macallan 18 Years Old Single Malt", Price = 8500000 },
                                    new MenuItem { Name = "Rum Diplomatico", Description = "Diplomatic dismissed Reserva Exclusiva", Price = 1800000 },
                                    new MenuItem { Name = "Vodka Grey Goose", Description = "Grey Goose Vodka", Price = 2200000 },
                                    new MenuItem { Name = "Gin Hendrick's", Description = "Hendrick's Gin", Price = 1500000 }
                                }
                            },
                            new MenuCategory
                            {
                                Name = "Món Ăn Nhẹ",
                                Icon = "fas fa-pepper-hot",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Platter Phô Mai Int'l", Description = "Bộ sưu tập phô mai từ Pháp, Ý, Thụy Sĩ, bánh mì", Price = 450000 },
                                    new MenuItem { Name = "Carpaccio Thịt Bò", Description = "Thịt bò tái, dầu olive, phô mai parmesan, rocket", Price = 380000 },
                                    new MenuItem { Name = "Bruschetta", Description = "Bánh mì nướng, cà chua, tỏi, basil, mozzarella", Price = 220000 },
                                    new MenuItem { Name = "Nachos Mexico", Description = "Nachos, phô mai, ớt jalapeño, sốt guacamole", Price = 280000 }
                                }
                            },
                            new MenuCategory
                            {
                                Name = "Đồ Uống Không Cồn",
                                Icon = "fas fa-glass-water",
                                Items = new List<MenuItem>
                                {
                                    new MenuItem { Name = "Mocktail Paradise", Description = "Nước ép trái cây tổng hợp, siro, lá bạc hà", Price = 180000 },
                                    new MenuItem { Name = "Smoothie Dừa", Description = "Sinh tố dừa, chuối, xoài, đá xay", Price = 150000 },
                                    new MenuItem { Name = "Cà Phê Espresso", Description = "Espresso Ý nguyên chất", Price = 120000 },
                                    new MenuItem { Name = "Trà Thảo Mộc", Description = "Trà thảo mộc, mật ong, chanh", Price = 100000 }
                                }
                            }
                        }
                    };
                
                default:
                    return null;
            }
        }

        public IActionResult Facilities()
        {
            return View();
        }

        public IActionResult FitnessSchedule()
        {
            return View();
        }

        public IActionResult WaterActivities()
        {
            return View();
        }

        public IActionResult LittleExplorers()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartWaterActivityReservation([FromBody] Models.WaterActivityRequest req)
        {
            try
            {
                if (req == null || string.IsNullOrWhiteSpace(req.ActivityName) ||
                    string.IsNullOrWhiteSpace(req.CustomerName) || string.IsNullOrWhiteSpace(req.CustomerEmail) ||
                    string.IsNullOrWhiteSpace(req.CustomerPhone) || req.Guests <= 0 || req.ActivityDate == default)
                {
                    return Json(new { success = false, message = "Vui lòng điền đầy đủ thông tin bắt buộc." });
                }

                // Validate date
                if (req.ActivityDate < DateTime.Today)
                {
                    return Json(new { success = false, message = "Ngày đăng ký không được trong quá khứ." });
                }

                // Validate email
                if (!System.Text.RegularExpressions.Regex.IsMatch(req.CustomerEmail, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                {
                    return Json(new { success = false, message = "Email không hợp lệ." });
                }

                // Tính giá cơ bản và discount để lưu vào pending request
                var pricePerPerson = ActivityPrices.ContainsKey(req.ActivityName) 
                    ? ActivityPrices[req.ActivityName] 
                    : 500000m;
                var baseTotal = pricePerPerson * req.Guests;
                decimal appliedDiscount = 0m;

                var user = await _userManager.GetUserAsync(User);
                if (user != null && !string.IsNullOrWhiteSpace(req.DiscountCode))
                {
                    var codeUpper = req.DiscountCode.Trim().ToUpper();
                    var promo = await _context.PromotionCodes
                        .Where(p => p.UserId == user.Id && p.Code.ToUpper() == codeUpper && 
                                    (p.Category == "water-activity" || p.Category == "wateractivity") && 
                                    !p.IsRedeemed)
                        .FirstOrDefaultAsync();
                    if (promo != null && (!promo.ExpiresAt.HasValue || promo.ExpiresAt.Value >= DateTime.UtcNow))
                    {
                        if (promo.DiscountType == "percent")
                        {
                            appliedDiscount = Math.Round(baseTotal * (promo.Value / 100m), 0);
                        }
                        else if (promo.DiscountType == "amount")
                        {
                            appliedDiscount = Math.Min(promo.Value, baseTotal);
                        }
                    }
                }

                req.DiscountAmount = appliedDiscount;
                req.Amount = Math.Max(0, baseTotal - appliedDiscount);

                // Create OTP and pending token
                var token = Guid.NewGuid().ToString("N");
                var rnd = new Random();
                var otp = rnd.Next(100000, 999999).ToString();
                var pending = new PendingWaterActivityReservation
                {
                    Request = req,
                    Otp = otp,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(10)
                };
                PendingWaterActivityReservations[token] = pending;

                // Send OTP via email
                var sent = _emailService != null && await _emailService.SendOtpEmailAsync(req.CustomerEmail, otp);
                if (!sent)
                {
                    _logger.LogWarning("Failed to send OTP email to {Email}. Falling back to preview.", req.CustomerEmail);
                }
                _logger.LogInformation("OTP for water activity token {Token}: {Otp}", token, otp);

                return Json(new {
                    success = true,
                    message = "Mã OTP đã được gửi. Vui lòng kiểm tra email để xác nhận.",
                    token,
                    otpPreview = sent ? null : otp
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting water activity reservation");
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại sau." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyWaterActivityReservation([FromBody] VerifyOtpRequest payload)
        {
            try
            {
                string token = payload?.Token;
                string otp = payload?.Otp;
                if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(otp))
                {
                    return Json(new { success = false, message = "Thiếu token hoặc OTP." });
                }

                if (!PendingWaterActivityReservations.TryGetValue(token, out var pending))
                {
                    return Json(new { success = false, message = "Phiên xác nhận không hợp lệ hoặc đã hết hạn." });
                }

                if (DateTime.UtcNow > pending.ExpiresAt)
                {
                    PendingWaterActivityReservations.TryRemove(token, out _);
                    return Json(new { success = false, message = "OTP đã hết hạn. Vui lòng gửi lại yêu cầu đăng ký." });
                }

                if (!string.Equals(otp, pending.Otp, StringComparison.Ordinal))
                {
                    return Json(new { success = false, message = "OTP không đúng. Vui lòng thử lại." });
                }

                var req = pending.Request;
                var user = await _userManager.GetUserAsync(User);

                // Tạo booking với status Pending để admin xử lý
                var booking = new WaterActivityBooking
                {
                    UserId = user?.Id, // null nếu là guest
                    ActivityName = req.ActivityName,
                    ActivityDate = req.ActivityDate,
                    ActivityTime = req.ActivityTime ?? "09:00",
                    Guests = req.Guests,
                    CustomerName = req.CustomerName,
                    CustomerEmail = req.CustomerEmail,
                    CustomerPhone = req.CustomerPhone,
                    Notes = req.Notes,
                    TotalAmount = req.Amount ?? 0m,
                    PaymentMethod = req.PaymentMethod ?? "beach_club",
                    Status = "Pending",
                    BookingDate = DateTime.Now,
                    DiscountCode = req.DiscountCode,
                    DiscountAmount = req.DiscountAmount ?? 0m
                };

                _context.WaterActivityBookings.Add(booking);
                await _context.SaveChangesAsync();

                // Tạo mã xác nhận
                booking.ConfirmationCode = "WAT-" + booking.Id.ToString("D6");
                await _context.SaveChangesAsync();

                // Gửi email xác nhận đăng ký (fire and forget)
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await _emailService.SendWaterActivityBookingConfirmationEmailAsync(booking);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to send water activity booking confirmation email for booking {booking.Id}");
                    }
                });

                // Đánh dấu mã giảm giá đã sử dụng (nếu có)
                if (user != null && !string.IsNullOrWhiteSpace(req.DiscountCode) && (req.DiscountAmount ?? 0) > 0)
                {
                    var codeUpper = req.DiscountCode.Trim().ToUpper();
                    var promo = await _context.PromotionCodes
                        .Where(p => p.UserId == user.Id && p.Code.ToUpper() == codeUpper && 
                                    (p.Category == "water-activity" || p.Category == "wateractivity") && 
                                    !p.IsRedeemed)
                        .FirstOrDefaultAsync();
                    if (promo != null)
                    {
                        promo.IsRedeemed = true;
                        await _context.SaveChangesAsync();
                    }
                }

                PendingWaterActivityReservations.TryRemove(token, out _);

                return Json(new { success = true, message = "Đăng ký thành công! Email xác nhận đã được gửi đến bạn. Bộ phận Beach Club sẽ liên hệ với bạn sớm nhất. Mã đăng ký: " + booking.ConfirmationCode, bookingId = booking.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying water activity reservation");
                _logger.LogError("Exception details: Message={Message}, StackTrace={StackTrace}", ex.Message, ex.StackTrace ?? "No stack trace");
                if (ex.InnerException != null)
                {
                    _logger.LogError("Inner exception: Message={Message}", ex.InnerException.Message);
                }
                
                // Trả về message lỗi chi tiết hơn cho debugging
                var errorMessage = $"Có lỗi xảy ra: {ex.Message}";
                if (ex.InnerException != null)
                {
                    errorMessage += $" | Chi tiết: {ex.InnerException.Message}";
                }
                
                return Json(new { success = false, message = errorMessage });
            }
        }

        public IActionResult Spa()
        {
            var treatments = new List<SpaTreatment>
            {
                new SpaTreatment { Name = "Massage Thư Giãn Toàn Thân", DurationMinutes = 60, Price = 1200000, Description = "Kết hợp tinh dầu thảo mộc giúp thư giãn sâu.", ImageUrl = "https://images.pexels.com/photos/3757952/pexels-photo-3757952.jpeg", Category = "Massage" },
                new SpaTreatment { Name = "Massage Đá Nóng", DurationMinutes = 75, Price = 1500000, Description = "Chườm đá núi lửa giải phóng căng cơ.", ImageUrl = "https://images.pexels.com/photos/3865792/pexels-photo-3865792.jpeg", Category = "Massage" },
                new SpaTreatment { Name = "Chăm Sóc Da Mặt Signature", DurationMinutes = 60, Price = 1400000, Description = "Làm sạch sâu, cấp ẩm với tinh chất thiên nhiên.", ImageUrl = "https://images.pexels.com/photos/3738345/pexels-photo-3738345.jpeg", Category = "Facial" },
                new SpaTreatment { Name = "Tẩy Tế Bào Chết Toàn Thân", DurationMinutes = 45, Price = 900000, Description = "Muối biển & thảo mộc địa phương, làn da mịn màng.", ImageUrl = "https://images.pexels.com/photos/3738341/pexels-photo-3738341.jpeg", Category = "Body" },
                new SpaTreatment { Name = "Xông Hơi & Jacuzzi", DurationMinutes = 30, Price = 400000, Description = "Thư giãn, mở lỗ chân lông, giải độc tố.", ImageUrl = "https://images.pexels.com/photos/3865793/pexels-photo-3865793.jpeg", Category = "Wellness" }
            };

            return View("Spa", treatments);
        }
        public IActionResult Pool()
        {
            return View();
        }

        public IActionResult Offers()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        public async Task<IActionResult> RoomDetails()
        {
            var roomModel = await _context.Rooms.FirstOrDefaultAsync(r => r.Type == "Deluxe Ocean View");
            if (roomModel == null) return NotFound();
            return View(roomModel);
        }



        public async Task<IActionResult> PresidentialSuite()
        {
            var roomModel = await _context.Rooms.FirstOrDefaultAsync(r => r.Type == "Presidential Suite");
            if (roomModel == null) return NotFound();
            return View(roomModel);
        }

        public async Task<IActionResult> BungalowGarden()
        {
            var roomModel = await _context.Rooms
                                          .FirstOrDefaultAsync(r => r.Type == "Garden View Bungalow");
            if (roomModel == null) return NotFound();
            return View(roomModel);
        }

        public async Task<IActionResult> SuperiorGardenView()
        {
            var roomModel = await _context.Rooms
                                          .FirstOrDefaultAsync(r => r.Type == "Superior Garden View");
            if (roomModel == null) return NotFound();

            // Tính toán availability cho phòng này
            var roomInstances = await _context.RoomInstances
                .Where(ri => ri.RoomId == roomModel.Id)
                .ToListAsync();

            var today = DateTime.Today;
            var bookedRooms = await _context.Bookings
                .Where(b => roomInstances.Select(ri => ri.Id).Contains(b.RoomInstanceId) && 
                           b.Status != "Cancelled" &&
                           b.CheckInDate <= today && 
                           b.CheckOutDate > today)
                .CountAsync();

            var availableRooms = Math.Max(0, roomInstances.Count() - bookedRooms);

            ViewBag.AvailableRooms = availableRooms;
            ViewBag.TotalRooms = roomInstances.Count();
            ViewBag.BookedRooms = bookedRooms;

            return View(roomModel);
        }

        public async Task<IActionResult> DeluxeCityView()
        {
            var roomModel = await _context.Rooms
                                          .FirstOrDefaultAsync(r => r.Type == "Deluxe City View");
            if (roomModel == null) return NotFound();

            // Tính toán availability cho phòng này
            var roomInstances = await _context.RoomInstances
                .Where(ri => ri.RoomId == roomModel.Id)
                .ToListAsync();

            var today = DateTime.Today;
            var bookedRooms = await _context.Bookings
                .Where(b => roomInstances.Select(ri => ri.Id).Contains(b.RoomInstanceId) && 
                           b.Status != "Cancelled" &&
                           b.CheckInDate <= today && 
                           b.CheckOutDate > today)
                .CountAsync();

            var availableRooms = Math.Max(0, roomInstances.Count() - bookedRooms);

            ViewBag.AvailableRooms = availableRooms;
            ViewBag.TotalRooms = roomInstances.Count();
            ViewBag.BookedRooms = bookedRooms;

            return View(roomModel);
        }

        public async Task<IActionResult> PrivatePoolVilla()
        {
            // Tìm phòng có tên là "Private Pool Villa" trong database
            var roomModel = await _context.Rooms
                                          .FirstOrDefaultAsync(r => r.Type == "Private Pool Villa");
            
            if (roomModel == null)
            {
                return NotFound(); // Không tìm thấy phòng trong DB
            }
            
            // Gửi đối tượng roomModel (chứa đầy đủ thông tin) đến View
            return View(roomModel);
            
            }

        public async Task<IActionResult> OceanfrontVilla()
        {
            var room = await _context.Rooms.FirstOrDefaultAsync(r => r.Type == "Oceanfront Residence Villa");
            if (room == null) return NotFound();
            return View(room);
        }

        public async Task<IActionResult> Rooms()
        {
            // Lấy TẤT CẢ các phòng từ database và sắp xếp theo giá
            var allRooms = await _context.Rooms.OrderBy(r => r.PricePerNight).ToListAsync();

            // Tính toán số lượng phòng còn lại cho mỗi hạng phòng
            var roomsWithAvailability = new List<RoomWithAvailabilityViewModel>();

            foreach (var room in allRooms)
            {
                // Lấy tất cả room instances của hạng phòng này
                var roomInstances = await _context.RoomInstances
                    .Where(ri => ri.RoomId == room.Id)
                    .ToListAsync();

                // Đếm số phòng đã được đặt cho ngày hiện tại (không bao gồm cancelled)
                var today = DateTime.Today;
                var bookedRooms = await _context.Bookings
                    .Where(b => roomInstances.Select(ri => ri.Id).Contains(b.RoomInstanceId) && 
                               b.Status != "Cancelled" &&
                               b.CheckInDate <= today && 
                               b.CheckOutDate > today)
                    .CountAsync();

                var availableRooms = roomInstances.Count() - bookedRooms;

                roomsWithAvailability.Add(new RoomWithAvailabilityViewModel
                {
                    Id = room.Id,
                    Type = room.Type,
                    Description = room.Description,
                    ImageUrl = room.ImageUrl,
                    PricePerNight = room.PricePerNight,
                    MaxOccupancy = room.MaxOccupancy,
                    MaxChildren = room.MaxChildren,
                    Area = room.Area,
                    TotalRooms = roomInstances.Count(),
                    AvailableRooms = Math.Max(0, availableRooms), // Đảm bảo không âm
                    BookedRooms = bookedRooms
                });
            }

            // Gửi danh sách phòng với thông tin availability đến View
            return View(roomsWithAvailability);
        }

        // GET: Home/LoginUser
        public async Task<IActionResult> LoginUser(string returnUrl = null)
        {
            // Clear the existing external cookie to ensure a clean login process
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            
            ViewData["ExternalLogins"] = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: Home/LoginUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LoginUser(LoginViewModel model, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);
            
            if (result.Succeeded)
            {
                _logger.LogInformation("User logged in.");
                
                // Redirect to returnUrl if provided, otherwise go to home
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction("Index", "Home");
            }
            
            if (result.IsLockedOut)
            {
                _logger.LogWarning("User account locked out.");
                ModelState.AddModelError(string.Empty, "Tài khoản đã bị khóa. Vui lòng thử lại sau.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
            }

            return View(model);
        }

        // GET: Home/RegisterUser
        public IActionResult RegisterUser()
        {
            return View();
        }

        // POST: Home/RegisterUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterUser(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new LuxuryResortUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                PhoneNumber = model.PhoneNumber,
                DateOfBirth = model.DateOfBirth,
                Address = model.Address,
                Nationality = model.Nationality,
                PassportNumber = model.PassportNumber
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                _logger.LogInformation("User created a new account with password.");
                
                // Gán role "Customer" cho user mới
                await _userManager.AddToRoleAsync(user, "Customer");
                
                // Đăng nhập tự động sau khi đăng ký
                await _signInManager.SignInAsync(user, isPersistent: false);
                
                return RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }
    }
}
