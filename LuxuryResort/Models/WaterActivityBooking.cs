using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LuxuryResort.Areas.Identity.Data;

namespace LuxuryResort.Models
{
    public class WaterActivityBooking
    {
        [Key]
        public int Id { get; set; }

        public string? UserId { get; set; }
        [ForeignKey("UserId")]
        public LuxuryResortUser? User { get; set; }

        [Required]
        [MaxLength(100)]
        public string ActivityName { get; set; } = string.Empty;

        [Required]
        public DateTime ActivityDate { get; set; }

        [Required]
        [MaxLength(20)]
        public string ActivityTime { get; set; } = string.Empty;

        [Required]
        [Range(1, 50)]
        public int Guests { get; set; }

        [Required]
        [MaxLength(200)]
        public string CustomerName { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        [EmailAddress]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string CustomerPhone { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Notes { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [MaxLength(50)]
        public string? PaymentMethod { get; set; } // "vnpay", "hotel"

        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "Pending"; // "Pending", "Payment_Pending", "Confirmed", "Completed", "Cancelled"

        [Required]
        public DateTime BookingDate { get; set; } = DateTime.Now;

        [MaxLength(20)]
        public string? ConfirmationCode { get; set; }

        [MaxLength(100)]
        public string? DiscountCode { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountAmount { get; set; } = 0;
    }
}
