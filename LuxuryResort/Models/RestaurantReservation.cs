using System;
using System.ComponentModel.DataAnnotations;

namespace LuxuryResort.Models
{
    public class RestaurantReservation
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Tên nhà hàng")]
        public string RestaurantName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Họ và tên")]
        public string CustomerName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Email")]
        [EmailAddress]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Số điện thoại")]
        public string CustomerPhone { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Số người")]
        public int GuestCount { get; set; }

        [Required]
        [Display(Name = "Ngày đặt")]
        [DataType(DataType.Date)]
        public DateTime ReservationDate { get; set; }

        [Required]
        [Display(Name = "Giờ đặt")]
        public string ReservationTime { get; set; } = string.Empty;

        [Display(Name = "Ghi chú đặc biệt")]
        public string? SpecialRequests { get; set; }

        [Display(Name = "Loại tiệc")]
        public string? PartyType { get; set; }

        [Display(Name = "Trạng thái")]
        public string Status { get; set; } = "Pending"; // Pending, Confirmed, Cancelled, Completed

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}

