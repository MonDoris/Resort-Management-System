namespace LuxuryResort.Models
{
    public class ReservationRequest
    {
        public string RestaurantName { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public int? GuestCount { get; set; }
        public DateTime? ReservationDate { get; set; }
        public string ReservationTime { get; set; } = string.Empty;
        public string? SpecialRequests { get; set; }
        public string? ItemName { get; set; }
        public string? PartyType { get; set; }
        public string? PaymentMethod { get; set; }
        public decimal? Amount { get; set; }
        public string? DiscountCode { get; set; }
    }
}

