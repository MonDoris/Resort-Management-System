using LuxuryResort.Models;

namespace LuxuryResort.Services
{
    public interface IEmailService
    {
        Task<bool> SendOtpEmailAsync(string email, string otp);
        Task<bool> SendPasswordResetEmailAsync(string email, string resetLink);
        Task<bool> SendBookingConfirmationEmailAsync(Booking booking);
        Task<bool> SendRestaurantReservationConfirmationEmailAsync(RestaurantReservation reservation);
        Task<bool> SendWaterActivityBookingConfirmationEmailAsync(WaterActivityBooking booking);
    }
}
