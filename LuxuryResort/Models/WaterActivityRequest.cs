using System;
using System.ComponentModel.DataAnnotations;

namespace LuxuryResort.Models
{
    public class WaterActivityRequest
    {
        [Required]
        public string ActivityName { get; set; }

        [Required]
        public DateTime ActivityDate { get; set; }

        [Required]
        public string ActivityTime { get; set; }

        [Required]
        [Range(1, 50)]
        public int Guests { get; set; }

        [Required]
        public string CustomerName { get; set; }

        [Required]
        [EmailAddress]
        public string CustomerEmail { get; set; }

        [Required]
        public string CustomerPhone { get; set; }

        public string? Notes { get; set; }

        public string PaymentMethod { get; set; } = "beach_club"; // "beach_club"

        public decimal? Amount { get; set; }

        public string? DiscountCode { get; set; }

        public decimal? DiscountAmount { get; set; }
    }
}




