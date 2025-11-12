using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LuxuryResort.Models
{
    public class PromotionCode
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(32)]
        public string Code { get; set; } = string.Empty;

        // booking | spa | restaurant
        [Required]
        [MaxLength(32)]
        public string Category { get; set; } = string.Empty;

        // percent | amount
        [Required]
        [MaxLength(16)]
        public string DiscountType { get; set; } = "percent";

        [Column(TypeName = "decimal(18,2)")]
        public decimal Value { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ExpiresAt { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public bool IsRedeemed { get; set; } = false;
    }
}




