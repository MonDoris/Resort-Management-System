using LuxuryResort.Data;
using LuxuryResort.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace LuxuryResort.Areas.Admin.Controllers
{
    public class RestaurantReservationsController : BaseController
    {
        private readonly LuxuryResortContext _context;

        public RestaurantReservationsController(LuxuryResortContext context)
        {
            _context = context;
        }

        // GET: Admin/RestaurantReservations
        public async Task<IActionResult> Index(
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string status = null,
            string restaurantName = null,
            int page = 1,
            int pageSize = 10)
        {
            var query = _context.RestaurantReservations.AsQueryable();

            // Filter by date
            if (fromDate.HasValue)
            {
                query = query.Where(r => r.ReservationDate >= fromDate.Value);
            }
            if (toDate.HasValue)
            {
                query = query.Where(r => r.ReservationDate <= toDate.Value);
            }

            // Filter by status
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(r => r.Status == status);
            }

            // Filter by restaurant name
            if (!string.IsNullOrWhiteSpace(restaurantName))
            {
                query = query.Where(r => r.RestaurantName.Contains(restaurantName));
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var reservations = await query
                .OrderByDescending(r => r.CreatedAt)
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
            ViewBag.RestaurantName = restaurantName;

            // Get distinct statuses for dropdown
            ViewBag.Statuses = await _context.RestaurantReservations
                .Select(r => r.Status)
                .Distinct()
                .OrderBy(s => s)
                .ToListAsync();

            // Get distinct restaurant names for dropdown
            ViewBag.RestaurantNames = await _context.RestaurantReservations
                .Select(r => r.RestaurantName)
                .Distinct()
                .OrderBy(n => n)
                .ToListAsync();

            return View(reservations);
        }

        // GET: Admin/RestaurantReservations/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var reservation = await _context.RestaurantReservations
                .FirstOrDefaultAsync(m => m.Id == id);

            if (reservation == null)
            {
                return NotFound();
            }

            return View(reservation);
        }

        // POST: Admin/RestaurantReservations/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var reservation = await _context.RestaurantReservations.FindAsync(id);
            if (reservation == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đặt chỗ." });
            }

            reservation.Status = status;
            _context.Update(reservation);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Cập nhật trạng thái thành công." });
        }

        // POST: Admin/RestaurantReservations/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var reservation = await _context.RestaurantReservations.FindAsync(id);
            if (reservation != null)
            {
                _context.RestaurantReservations.Remove(reservation);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Đã xóa đặt chỗ thành công.";
            }
            else
            {
                TempData["ErrorMessage"] = "Không tìm thấy đặt chỗ để xóa.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}

