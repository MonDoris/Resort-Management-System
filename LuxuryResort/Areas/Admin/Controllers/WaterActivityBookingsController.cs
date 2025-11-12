using LuxuryResort.Data;
using LuxuryResort.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace LuxuryResort.Areas.Admin.Controllers
{
    public class WaterActivityBookingsController : BaseController
    {
        private readonly LuxuryResortContext _context;

        public WaterActivityBookingsController(LuxuryResortContext context)
        {
            _context = context;
        }

        // GET: Admin/WaterActivityBookings
        public async Task<IActionResult> Index(
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string status = null,
            string activityName = null,
            int page = 1,
            int pageSize = 10)
        {
            var query = _context.WaterActivityBookings
                .Include(w => w.User)
                .AsQueryable();

            // Filter by activity date
            if (fromDate.HasValue)
            {
                query = query.Where(w => w.ActivityDate >= fromDate.Value);
            }
            if (toDate.HasValue)
            {
                query = query.Where(w => w.ActivityDate <= toDate.Value);
            }

            // Filter by status
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(w => w.Status == status);
            }

            // Filter by activity name
            if (!string.IsNullOrWhiteSpace(activityName))
            {
                query = query.Where(w => w.ActivityName.Contains(activityName));
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var bookings = await query
                .OrderByDescending(w => w.BookingDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalPages;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.Status = status;
            ViewBag.ActivityName = activityName;

            // Get distinct statuses for dropdown
            ViewBag.Statuses = await _context.WaterActivityBookings
                .Select(w => w.Status)
                .Distinct()
                .OrderBy(s => s)
                .ToListAsync();

            // Get distinct activity names for dropdown
            ViewBag.ActivityNames = await _context.WaterActivityBookings
                .Select(w => w.ActivityName)
                .Distinct()
                .OrderBy(n => n)
                .ToListAsync();

            return View(bookings);
        }

        // GET: Admin/WaterActivityBookings/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var booking = await _context.WaterActivityBookings
                .Include(w => w.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            return View(booking);
        }

        // POST: Admin/WaterActivityBookings/UpdateStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var booking = await _context.WaterActivityBookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound();
            }

            booking.Status = status;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Cập nhật trạng thái thành công!";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Admin/WaterActivityBookings/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var booking = await _context.WaterActivityBookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound();
            }

            booking.Status = "Cancelled";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đã hủy đăng ký thành công!";
            return RedirectToAction(nameof(Index));
        }
    }
}



