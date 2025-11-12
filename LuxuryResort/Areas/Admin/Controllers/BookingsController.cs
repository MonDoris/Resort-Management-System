using LuxuryResort.Data;
using LuxuryResort.Areas.Admin.Models; // Ensure this is the correct namespace for your ViewModel
using LuxuryResort.Areas.Identity.Data;
using LuxuryResort.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using System;

namespace LuxuryResort.Areas.Admin.Controllers
{
    public class BookingsController : BaseController // Assuming BaseController is your admin base
    {
        private readonly LuxuryResortContext _context;
        private readonly UserManager<LuxuryResortUser> _userManager;

        public BookingsController(LuxuryResortContext context, UserManager<LuxuryResortUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string filterType = "booking", // booking, checkin, checkout
            string status = null,
            int page = 1,
            int pageSize = 10)
        {
            var query = _context.Bookings
                .Include(b => b.User)
                .Include(b => b.RoomInstance)
                    .ThenInclude(ri => ri.Room)
                .AsQueryable();

            // Filter theo loại ngày
            if (fromDate.HasValue || toDate.HasValue)
            {
                switch (filterType?.ToLower())
                {
                    case "checkin":
                        if (fromDate.HasValue) query = query.Where(b => b.CheckInDate.Date >= fromDate.Value.Date);
                        if (toDate.HasValue) query = query.Where(b => b.CheckInDate.Date <= toDate.Value.Date);
                        ViewBag.FilterType = "checkin";
                        ViewBag.FilterLabel = "Lọc theo ngày nhận phòng";
                        break;
                    case "checkout":
                        if (fromDate.HasValue) query = query.Where(b => b.CheckOutDate.Date >= fromDate.Value.Date);
                        if (toDate.HasValue) query = query.Where(b => b.CheckOutDate.Date <= toDate.Value.Date);
                        ViewBag.FilterType = "checkout";
                        ViewBag.FilterLabel = "Lọc theo ngày trả phòng";
                        break;
                    case "booking":
                    default:
                        if (fromDate.HasValue) query = query.Where(b => b.BookingDate.Date >= fromDate.Value.Date);
                        if (toDate.HasValue) query = query.Where(b => b.BookingDate.Date <= toDate.Value.Date);
                        ViewBag.FilterType = "booking";
                        ViewBag.FilterLabel = "Lọc theo ngày đặt phòng";
                        break;
                }
            }

            // Filter theo trạng thái
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(b => b.Status == status);
                ViewBag.SelectedStatus = status;
            }

            // Count total before pagination
            var totalCount = await query.CountAsync();
            
            // Pagination
            var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
            page = Math.Max(1, Math.Min(page, totalPages));
            
            var bookings = await query
                .OrderByDescending(b => b.BookingDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(b => new BookingAdminViewModel
                {
                    Id = b.Id,
                    GuestName = b.User.FullName,
                    RoomType = b.RoomInstance.Room.Type,
                    RoomNumber = b.RoomInstance.RoomNumber,
                    CheckInDate = b.CheckInDate,
                    CheckOutDate = b.CheckOutDate,
                    PaymentMethod = b.PaymentMethod ?? "N/A",
                    TotalPrice = b.TotalAmount,
                    Status = b.Status,
                    BookingDate = b.BookingDate,
                    ConfirmationCode = b.ConfirmationCode,
                    PaymentCode = b.PaymentCode
                })
                .ToListAsync();

            // Pass filter values to view
            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;
            ViewBag.FilterType = filterType ?? "booking";
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;

            // Get distinct statuses for dropdown
            ViewBag.Statuses = await _context.Bookings
                .Select(b => b.Status)
                .Distinct()
                .OrderBy(s => s)
                .ToListAsync();

            return View(bookings);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.RoomInstance)
                    .ThenInclude(ri => ri.Room)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            return View(booking);
        }

        // Admin xác nhận khách đã thanh toán và đối soát thành công
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApprovePayment(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound();
            }

            if (booking.Status == "Awaiting_Admin")
            {
                booking.Status = "Confirmed";
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // Admin từ chối (không nhận được tiền, sai nội dung...)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectPayment(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound();
            }

            if (booking.Status == "Awaiting_Admin")
            {
                booking.Status = "Payment_Pending"; // trả về chờ thanh toán lại
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound();
            }

            booking.Status = "Cancelled";
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            // Lấy danh sách khách hàng (users có role Customer)
            var customersInDb = await _userManager.GetUsersInRoleAsync("Customer");
            var customers = customersInDb
                .OrderBy(u => u.FullName ?? u.Email)
                .Select(u => new { u.Id, FullName = u.FullName ?? u.Email, u.Email })
                .ToList();

            // Lấy danh sách hạng phòng
            var rooms = await _context.Rooms
                .OrderBy(r => r.Type)
                .ToListAsync();

            // Lấy danh sách room instances cho dropdown chọn phòng cụ thể (tùy chọn)
            var roomInstances = await _context.RoomInstances
                .Include(ri => ri.Room)
                .OrderBy(ri => ri.Room.Type)
                .ThenBy(ri => ri.RoomNumber)
                .ToListAsync();

            ViewBag.Customers = customers;
            ViewBag.Rooms = rooms;
            ViewBag.RoomInstances = roomInstances;
            ViewBag.PaymentMethods = new List<string> { "hotel", "vnpay" };

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string userId,
            string customerType,
            string? customerFullName,
            string? customerEmail,
            string? customerPhone,
            DateTime? customerDateOfBirth,
            int roomId,
            int? roomInstanceId,
            DateTime checkInDate,
            DateTime checkOutDate,
            int adults,
            int children,
            decimal? totalAmount,
            string? specialRequest,
            string paymentMethod,
            string status)
        {
            // Validation
            if (checkInDate >= checkOutDate)
            {
                ModelState.AddModelError("", "Ngày check-out phải sau ngày check-in");
            }

            if (adults <= 0)
            {
                ModelState.AddModelError("", "Số người lớn phải lớn hơn 0");
            }

            LuxuryResortUser user = null;
            
            // Xóa validation cho userId nếu đang tạo khách hàng mới
            if (customerType == "new")
            {
                ModelState.Remove("userId");
                
                // Tạo hoặc lấy khách hàng mới
                if (string.IsNullOrWhiteSpace(customerFullName) || string.IsNullOrWhiteSpace(customerEmail))
                {
                    ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin khách hàng (Họ tên và Email)");
                }
                else
                {
                    user = await _userManager.FindByEmailAsync(customerEmail);
                    
                    if (user == null)
                    {
                        user = new LuxuryResortUser
                        {
                            UserName = customerEmail,
                            Email = customerEmail,
                            EmailConfirmed = true,
                            FullName = customerFullName,
                            PhoneNumber = customerPhone,
                            DateOfBirth = customerDateOfBirth
                        };

                        var password = GenerateRandomPassword();
                        var result = await _userManager.CreateAsync(user, password);

                        if (result.Succeeded)
                        {
                            await _userManager.AddToRoleAsync(user, "Customer");
                        }
                        else
                        {
                            foreach (var error in result.Errors)
                            {
                                ModelState.AddModelError("", error.Description);
                            }
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrWhiteSpace(customerFullName))
                            user.FullName = customerFullName;
                        if (!string.IsNullOrWhiteSpace(customerPhone))
                            user.PhoneNumber = customerPhone;
                        if (customerDateOfBirth.HasValue)
                            user.DateOfBirth = customerDateOfBirth;
                        
                        await _userManager.UpdateAsync(user);
                        
                        if (!await _userManager.IsInRoleAsync(user, "Customer"))
                        {
                            await _userManager.AddToRoleAsync(user, "Customer");
                        }
                    }
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(userId))
                {
                    ModelState.AddModelError("userId", "Vui lòng chọn khách hàng");
                }
                else
                {
                    user = await _context.Users.FindAsync(userId);
                    if (user == null)
                    {
                        ModelState.AddModelError("userId", "Khách hàng không tồn tại");
                    }
                }
            }

            var room = await _context.Rooms.FindAsync(roomId);
            if (room == null)
            {
                ModelState.AddModelError("", "Hạng phòng không tồn tại");
            }

            if (user == null)
            {
                var customersInDb = await _userManager.GetUsersInRoleAsync("Customer");
                var customers = customersInDb
                    .OrderBy(u => u.FullName ?? u.Email)
                    .Select(u => new { u.Id, FullName = u.FullName ?? u.Email, u.Email })
                    .ToList();

                var rooms = await _context.Rooms
                    .OrderBy(r => r.Type)
                    .ToListAsync();

                var roomInstances = await _context.RoomInstances
                    .Include(ri => ri.Room)
                    .OrderBy(ri => ri.Room.Type)
                    .ThenBy(ri => ri.RoomNumber)
                    .ToListAsync();

                ViewBag.Customers = customers;
                ViewBag.Rooms = rooms;
                ViewBag.RoomInstances = roomInstances;
                ViewBag.PaymentMethods = new List<string> { "hotel", "vnpay" };

                return View();
            }

            // Nếu có chỉ định roomInstanceId, kiểm tra phòng có trống không
            int selectedRoomInstanceId = 0;
            if (roomInstanceId.HasValue)
            {
                // Kiểm tra phòng cụ thể có trống không
                var isOccupied = await _context.Bookings
                    .AnyAsync(b => b.RoomInstanceId == roomInstanceId.Value &&
                                   b.Status != "Cancelled" &&
                                   checkInDate < b.CheckOutDate &&
                                   checkOutDate > b.CheckInDate);

                if (isOccupied)
                {
                    ModelState.AddModelError("", "Phòng đã được đặt trong khoảng thời gian này");
                }
                else
                {
                    selectedRoomInstanceId = roomInstanceId.Value;
                }
            }
            else
            {
                // Tự động chọn phòng trống đầu tiên
                var existingInstances = await _context.RoomInstances
                    .Where(ri => ri.RoomId == roomId)
                    .ToListAsync();

                var availableRoomInstanceIds = existingInstances.Select(ri => ri.Id).ToList();

                var bookedRoomInstanceIds = await _context.Bookings
                    .Where(b => availableRoomInstanceIds.Contains(b.RoomInstanceId) &&
                                b.Status != "Cancelled" &&
                                checkInDate < b.CheckOutDate &&
                                checkOutDate > b.CheckInDate)
                    .Select(b => b.RoomInstanceId)
                    .Distinct()
                    .ToListAsync();

                selectedRoomInstanceId = availableRoomInstanceIds.Except(bookedRoomInstanceIds).FirstOrDefault();

                if (selectedRoomInstanceId == 0)
                {
                    var totalRooms = existingInstances.Count;
                    var bookedCount = bookedRoomInstanceIds.Count;
                    // Đảm bảo bookedCount không vượt quá totalRooms
                    bookedCount = Math.Min(bookedCount, totalRooms);
                    ModelState.AddModelError("roomId", $"Hạng phòng đã kín trong khoảng ngày này ({bookedCount}/{totalRooms} phòng đã được đặt)");
                }
            }

            if (!ModelState.IsValid || user == null)
            {
                // Reload form data
                var customersInDb = await _userManager.GetUsersInRoleAsync("Customer");
                var customers = customersInDb
                    .OrderBy(u => u.FullName ?? u.Email)
                    .Select(u => new { u.Id, FullName = u.FullName ?? u.Email, u.Email })
                    .ToList();

                var rooms = await _context.Rooms
                    .OrderBy(r => r.Type)
                    .ToListAsync();

                var roomInstances = await _context.RoomInstances
                    .Include(ri => ri.Room)
                    .OrderBy(ri => ri.Room.Type)
                    .ThenBy(ri => ri.RoomNumber)
                    .ToListAsync();

                ViewBag.Customers = customers;
                ViewBag.Rooms = rooms;
                ViewBag.RoomInstances = roomInstances;
                ViewBag.PaymentMethods = new List<string> { "hotel", "vnpay" };

                return View();
            }

            // Tính giá nếu chưa có
            var numberOfNights = (checkOutDate - checkInDate).Days;
            if (numberOfNights <= 0) numberOfNights = 1;

            var finalAmount = totalAmount ?? (room.PricePerNight * numberOfNights);

            // Tạo booking
            var booking = new Booking
            {
                UserId = user.Id,
                RoomInstanceId = selectedRoomInstanceId,
                CheckInDate = checkInDate,
                CheckOutDate = checkOutDate,
                Adults = adults,
                Children = children,
                TotalAmount = finalAmount,
                SpecialRequest = specialRequest,
                PaymentMethod = paymentMethod ?? "hotel",
                Status = status ?? "Confirmed", // Mặc định là Confirmed cho admin
                BookingDate = DateTime.Now,
                ConfirmationCode = $"MLX{DateTime.Now:yyyyMMdd}{new Random().Next(1000, 9999)}"
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            var successMsg = $"Đã tạo đặt phòng thành công! Mã xác nhận: {booking.ConfirmationCode}";
            if (customerType == "new" && user != null && await _userManager.HasPasswordAsync(user))
            {
                successMsg += $" | Khách hàng mới đã được tạo: {user.Email}";
            }
            TempData["SuccessMessage"] = successMsg;
            return RedirectToAction(nameof(Index));
        }

        private string GenerateRandomPassword()
        {
            // Tạo mật khẩu ngẫu nhiên 12 ký tự với ký tự đặc biệt
            const string uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            const string lowercase = "abcdefghijklmnopqrstuvwxyz";
            const string digits = "0123456789";
            const string specialChars = "!@#$%^&*";
            
            var random = new Random();
            var password = new char[12];
            
            // Đảm bảo có ít nhất 1 ký tự từ mỗi loại
            password[0] = uppercase[random.Next(uppercase.Length)];
            password[1] = lowercase[random.Next(lowercase.Length)];
            password[2] = digits[random.Next(digits.Length)];
            password[3] = specialChars[random.Next(specialChars.Length)];
            
            // Điền các ký tự còn lại
            var allChars = uppercase + lowercase + digits + specialChars;
            for (int i = 4; i < 12; i++)
            {
                password[i] = allChars[random.Next(allChars.Length)];
            }
            
            // Xáo trộn mật khẩu
            for (int i = 0; i < password.Length; i++)
            {
                int randomIndex = random.Next(password.Length);
                char temp = password[i];
                password[i] = password[randomIndex];
                password[randomIndex] = temp;
            }
            
            return new string(password);
        }
    }
}