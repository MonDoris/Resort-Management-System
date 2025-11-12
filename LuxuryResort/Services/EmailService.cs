using LuxuryResort.Models;
using System.Net;
using System.Net.Mail;

namespace LuxuryResort.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<bool> SendOtpEmailAsync(string email, string otp)
        {
            try
            {
                var smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
                var smtpUsername = _configuration["EmailSettings:SmtpUsername"];
                var smtpPassword = _configuration["EmailSettings:SmtpPassword"];
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? smtpUsername;

                using var client = new SmtpClient(smtpHost, smtpPort);
                client.Credentials = new NetworkCredential(smtpUsername, smtpPassword);
                client.EnableSsl = true;

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail, "Manchester Luxury Resort"),
                    Subject = "Mã OTP xác nhận đặt chỗ - Manchester Luxury Resort",
                    Body = CreateOtpEmailBody(otp),
                    IsBodyHtml = true
                };

                mailMessage.To.Add(email);

                await client.SendMailAsync(mailMessage);
                _logger.LogInformation($"OTP email sent successfully to {email}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send OTP email to {email}");
                return false;
            }
        }

        public async Task<bool> SendPasswordResetEmailAsync(string email, string resetLink)
        {
            try
            {
                var smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
                var smtpUsername = _configuration["EmailSettings:SmtpUsername"];
                var smtpPassword = _configuration["EmailSettings:SmtpPassword"];
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? smtpUsername;

                using var client = new SmtpClient(smtpHost, smtpPort);
                client.Credentials = new NetworkCredential(smtpUsername, smtpPassword);
                client.EnableSsl = true;

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail, "Manchester Luxury Resort"),
                    Subject = "Đặt lại mật khẩu - Manchester Luxury Resort",
                    Body = CreatePasswordResetEmailBody(resetLink),
                    IsBodyHtml = true
                };

                mailMessage.To.Add(email);

                await client.SendMailAsync(mailMessage);
                _logger.LogInformation($"Password reset email sent successfully to {email}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send password reset email to {email}");
                return false;
            }
        }

        private string CreateOtpEmailBody(string otp)
        {
            return $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset='utf-8'>
                    <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .header {{ background: linear-gradient(135deg, #0a2d4d, #c5a47e); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                        .otp-code {{ background: #0a2d4d; color: white; font-size: 32px; font-weight: bold; padding: 20px; text-align: center; border-radius: 8px; margin: 20px 0; letter-spacing: 5px; }}
                        .footer {{ text-align: center; margin-top: 20px; color: #666; font-size: 14px; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>Manchester Luxury Resort</h1>
                            <p>Mã OTP đặt lại mật khẩu</p>
                        </div>
                        <div class='content'>
                            <h2>Xin chào,</h2>
                            <p>Bạn đã yêu cầu đặt lại mật khẩu cho tài khoản của mình.</p>
                            <p>Vui lòng sử dụng mã OTP sau để tiếp tục:</p>
                            <div class='otp-code'>{otp}</div>
                            <p><strong>Lưu ý:</strong></p>
                            <ul>
                                <li>Mã OTP này có hiệu lực trong 10 phút</li>
                                <li>Không chia sẻ mã này với bất kỳ ai</li>
                                <li>Nếu bạn không yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này</li>
                            </ul>
                        </div>
                        <div class='footer'>
                            <p>Trân trọng,<br>Đội ngũ Manchester Luxury Resort</p>
                        </div>
                    </div>
                </body>
                </html>";
        }

        private string CreatePasswordResetEmailBody(string resetLink)
        {
            return $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset='utf-8'>
                    <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .header {{ background: linear-gradient(135deg, #0a2d4d, #c5a47e); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                        .button {{ background: #0a2d4d; color: white; padding: 15px 30px; text-decoration: none; border-radius: 5px; display: inline-block; margin: 20px 0; }}
                        .footer {{ text-align: center; margin-top: 20px; color: #666; font-size: 14px; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>Manchester Luxury Resort</h1>
                            <p>Đặt lại mật khẩu</p>
                        </div>
                        <div class='content'>
                            <h2>Xin chào,</h2>
                            <p>Bạn đã yêu cầu đặt lại mật khẩu cho tài khoản của mình.</p>
                            <p>Vui lòng nhấp vào nút bên dưới để đặt lại mật khẩu:</p>
                            <a href='{resetLink}' class='button'>Đặt lại mật khẩu</a>
                            <p><strong>Lưu ý:</strong></p>
                            <ul>
                                <li>Liên kết này có hiệu lực trong 1 giờ</li>
                                <li>Nếu bạn không yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này</li>
                            </ul>
                        </div>
                        <div class='footer'>
                            <p>Trân trọng,<br>Đội ngũ Manchester Luxury Resort</p>
                        </div>
                    </div>
                </body>
                </html>";
        }

        public async Task<bool> SendBookingConfirmationEmailAsync(Booking booking)
        {
            try
            {
                if (booking == null || booking.User == null)
                {
                    _logger.LogWarning("Cannot send booking email: booking or user is null");
                    return false;
                }

                var smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
                var smtpUsername = _configuration["EmailSettings:SmtpUsername"];
                var smtpPassword = _configuration["EmailSettings:SmtpPassword"];
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? smtpUsername;

                using var client = new SmtpClient(smtpHost, smtpPort);
                client.Credentials = new NetworkCredential(smtpUsername, smtpPassword);
                client.EnableSsl = true;

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail, "Manchester Luxury Resort"),
                    Subject = $"Hóa đơn đặt phòng #{booking.ConfirmationCode} - Manchester Luxury Resort",
                    Body = CreateBookingConfirmationEmailBody(booking),
                    IsBodyHtml = true
                };

                mailMessage.To.Add(booking.User.Email);

                await client.SendMailAsync(mailMessage);
                _logger.LogInformation($"Booking confirmation email sent successfully to {booking.User.Email} for booking {booking.Id}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send booking confirmation email for booking {booking?.Id}");
                return false;
            }
        }

        private string CreateBookingConfirmationEmailBody(Booking booking)
        {
            var confirmationCode = booking.ConfirmationCode ?? $"MLR-{booking.Id:D6}";
            var checkInDate = booking.CheckInDate.ToString("dddd, dd/MM/yyyy", new System.Globalization.CultureInfo("vi-VN"));
            var checkOutDate = booking.CheckOutDate.ToString("dddd, dd/MM/yyyy", new System.Globalization.CultureInfo("vi-VN"));
            var bookingDate = booking.BookingDate.ToString("dd/MM/yyyy HH:mm");
            var numberOfNights = (booking.CheckOutDate - booking.CheckInDate).Days;
            var roomType = booking.RoomInstance?.Room?.Type ?? "N/A";
            var roomNumber = booking.RoomInstance?.RoomNumber ?? "Sẽ được thông báo";
            var customerName = booking.User?.FullName ?? booking.User?.Email ?? "Khách hàng";
            var customerEmail = booking.User?.Email ?? "";
            var totalAmount = booking.TotalAmount.ToString("N0");
            var paymentMethod = booking.PaymentMethod == "vnpay" ? "VNPay" : booking.PaymentMethod == "hotel" ? "Thanh toán tại khách sạn" : booking.PaymentMethod ?? "N/A";

            return $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset='utf-8'>
                    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                    <style>
                        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; line-height: 1.6; color: #333; background-color: #f4f4f4; margin: 0; padding: 0; }}
                        .email-container {{ max-width: 600px; margin: 20px auto; background-color: #ffffff; }}
                        .header {{ background: linear-gradient(135deg, #0a2d4d 0%, #1a4a6a 100%); color: white; padding: 40px 30px; text-align: center; }}
                        .header h1 {{ margin: 0; font-size: 28px; font-weight: 600; }}
                        .header p {{ margin: 10px 0 0 0; font-size: 14px; opacity: 0.9; }}
                        .content {{ padding: 30px; }}
                        .greeting {{ font-size: 18px; margin-bottom: 20px; color: #0a2d4d; }}
                        .confirmation-badge {{ background: #e8f5e9; border-left: 4px solid #4caf50; padding: 15px; margin: 20px 0; border-radius: 4px; }}
                        .confirmation-code {{ font-size: 24px; font-weight: bold; color: #0a2d4d; letter-spacing: 2px; }}
                        .booking-details {{ background: #f9f9f9; border-radius: 8px; padding: 25px; margin: 25px 0; }}
                        .detail-row {{ display: flex; justify-content: space-between; padding: 12px 0; border-bottom: 1px solid #e0e0e0; }}
                        .detail-row:last-child {{ border-bottom: none; }}
                        .detail-label {{ font-weight: 600; color: #666; }}
                        .detail-value {{ color: #333; text-align: right; }}
                        .section-title {{ font-size: 18px; font-weight: 600; color: #0a2d4d; margin: 30px 0 15px 0; padding-bottom: 10px; border-bottom: 2px solid #c5a47e; }}
                        .total-section {{ background: linear-gradient(135deg, #0a2d4d 0%, #1a4a6a 100%); color: white; padding: 20px; border-radius: 8px; margin: 25px 0; }}
                        .total-row {{ display: flex; justify-content: space-between; font-size: 20px; font-weight: bold; }}
                        .info-box {{ background: #fff3cd; border-left: 4px solid #ffc107; padding: 15px; margin: 20px 0; border-radius: 4px; }}
                        .info-box p {{ margin: 5px 0; }}
                        .footer {{ background: #f9f9f9; padding: 30px; text-align: center; border-top: 1px solid #e0e0e0; }}
                        .footer p {{ margin: 5px 0; color: #666; font-size: 14px; }}
                        .contact-info {{ margin-top: 15px; }}
                        .contact-info p {{ margin: 3px 0; }}
                        @media only screen and (max-width: 600px) {{
                            .email-container {{ width: 100% !important; }}
                            .detail-row {{ flex-direction: column; }}
                            .detail-value {{ text-align: left; margin-top: 5px; }}
                        }}
                    </style>
                </head>
                <body>
                    <div class='email-container'>
                        <div class='header'>
                            <h1>🏨 Manchester Luxury Resort</h1>
                            <p>Hóa đơn xác nhận đặt phòng</p>
                        </div>
                        
                        <div class='content'>
                            <div class='greeting'>
                                Kính chào <strong>{customerName}</strong>,
                            </div>
                            
                            <p>Cảm ơn bạn đã chọn <strong>Manchester Luxury Resort</strong> cho kỳ nghỉ của mình!</p>
                            
                            <div class='confirmation-badge'>
                                <p style='margin: 0 0 10px 0;'><strong>Mã đặt phòng:</strong></p>
                                <div class='confirmation-code'>{confirmationCode}</div>
                            </div>
                            
                            <div class='section-title'>📋 Chi tiết đặt phòng</div>
                            <div class='booking-details'>
                                <div class='detail-row'>
                                    <span class='detail-label'>Hạng phòng:</span>
                                    <span class='detail-value'>{roomType}</span>
                                </div>
                                <div class='detail-row'>
                                    <span class='detail-label'>Số phòng:</span>
                                    <span class='detail-value'>{roomNumber}</span>
                                </div>
                                <div class='detail-row'>
                                    <span class='detail-label'>Ngày nhận phòng:</span>
                                    <span class='detail-value'>{checkInDate} (sau 14:00)</span>
                                </div>
                                <div class='detail-row'>
                                    <span class='detail-label'>Ngày trả phòng:</span>
                                    <span class='detail-value'>{checkOutDate} (trước 12:00)</span>
                                </div>
                                <div class='detail-row'>
                                    <span class='detail-label'>Số đêm:</span>
                                    <span class='detail-value'>{numberOfNights} đêm</span>
                                </div>
                                <div class='detail-row'>
                                    <span class='detail-label'>Số khách:</span>
                                    <span class='detail-value'>{booking.Adults} người lớn, {booking.Children} trẻ em</span>
                                </div>
                                <div class='detail-row'>
                                    <span class='detail-label'>Ngày đặt:</span>
                                    <span class='detail-value'>{bookingDate}</span>
                                </div>
                                <div class='detail-row'>
                                    <span class='detail-label'>Phương thức thanh toán:</span>
                                    <span class='detail-value'>{paymentMethod}</span>
                                </div>
                            </div>
                            
                            <div class='total-section'>
                                <div class='total-row'>
                                    <span>Tổng tiền:</span>
                                    <span>{totalAmount} VNĐ</span>
                                </div>
                            </div>
                            
                            {(string.IsNullOrWhiteSpace(booking.SpecialRequest) ? "" : $@"
                            <div class='section-title'>💬 Yêu cầu đặc biệt</div>
                            <div class='info-box'>
                                <p>{booking.SpecialRequest}</p>
                            </div>")}
                            
                            <div class='section-title'>ℹ️ Thông tin quan trọng</div>
                            <div class='info-box'>
                                <p><strong>✓ Check-in:</strong> Sau 14:00 - Vui lòng mang theo CMND/CCCD hoặc Hộ chiếu</p>
                                <p><strong>✓ Check-out:</strong> Trước 12:00 - Có thể gia hạn (phụ phí) nếu cần</p>
                                <p><strong>✓ Hủy đặt phòng:</strong> Miễn phí hủy trước 48 giờ</p>
                                <p><strong>✓ Bữa sáng:</strong> Đã bao gồm cho tất cả khách</p>
                            </div>
                        </div>
                        
                        <div class='footer'>
                            <p><strong>Manchester Luxury Resort</strong></p>
                            <div class='contact-info'>
                                <p>📍 Bãi Dài, Cam Ranh, Khánh Hòa, Việt Nam</p>
                                <p>📞 (+84) 123 456 789</p>
                                <p>✉️ contact@manchesterluxury.com</p>
                            </div>
                            <p style='margin-top: 20px; font-size: 12px; color: #999;'>
                                Email này được gửi tự động. Vui lòng không trả lời email này.<br>
                                Nếu có thắc mắc, vui lòng liên hệ với chúng tôi qua số điện thoại hoặc email trên.
                            </p>
                        </div>
                    </div>
                </body>
                </html>";
        }

        public async Task<bool> SendRestaurantReservationConfirmationEmailAsync(RestaurantReservation reservation)
        {
            try
            {
                if (reservation == null || string.IsNullOrWhiteSpace(reservation.CustomerEmail))
                {
                    _logger.LogWarning("Cannot send restaurant reservation email: reservation or email is null");
                    return false;
                }

                var smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
                var smtpUsername = _configuration["EmailSettings:SmtpUsername"];
                var smtpPassword = _configuration["EmailSettings:SmtpPassword"];
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? smtpUsername;

                using var client = new SmtpClient(smtpHost, smtpPort);
                client.Credentials = new NetworkCredential(smtpUsername, smtpPassword);
                client.EnableSsl = true;

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail, "Manchester Luxury Resort"),
                    Subject = $"Xác nhận đặt chỗ nhà hàng - {reservation.RestaurantName} - Manchester Luxury Resort",
                    Body = CreateRestaurantReservationEmailBody(reservation),
                    IsBodyHtml = true
                };

                mailMessage.To.Add(reservation.CustomerEmail);

                await client.SendMailAsync(mailMessage);
                _logger.LogInformation($"Restaurant reservation confirmation email sent successfully to {reservation.CustomerEmail} for reservation {reservation.Id}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send restaurant reservation confirmation email for reservation {reservation?.Id}");
                return false;
            }
        }

        public async Task<bool> SendWaterActivityBookingConfirmationEmailAsync(WaterActivityBooking booking)
        {
            try
            {
                if (booking == null || string.IsNullOrWhiteSpace(booking.CustomerEmail))
                {
                    _logger.LogWarning("Cannot send water activity booking email: booking or email is null");
                    return false;
                }

                var smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
                var smtpUsername = _configuration["EmailSettings:SmtpUsername"];
                var smtpPassword = _configuration["EmailSettings:SmtpPassword"];
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? smtpUsername;

                using var client = new SmtpClient(smtpHost, smtpPort);
                client.Credentials = new NetworkCredential(smtpUsername, smtpPassword);
                client.EnableSsl = true;

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail, "Manchester Luxury Resort"),
                    Subject = $"Xác nhận đăng ký hoạt động biển - {booking.ActivityName} - Manchester Luxury Resort",
                    Body = CreateWaterActivityBookingEmailBody(booking),
                    IsBodyHtml = true
                };

                mailMessage.To.Add(booking.CustomerEmail);

                await client.SendMailAsync(mailMessage);
                _logger.LogInformation($"Water activity booking confirmation email sent successfully to {booking.CustomerEmail} for booking {booking.Id}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send water activity booking confirmation email for booking {booking?.Id}");
                return false;
            }
        }

        private string CreateRestaurantReservationEmailBody(RestaurantReservation reservation)
        {
            var reservationCode = $"RES-{reservation.Id:D6}";
            var customerName = reservation.CustomerName ?? "Quý khách";
            var reservationDate = reservation.ReservationDate.ToString("dddd, dd/MM/yyyy", new System.Globalization.CultureInfo("vi-VN"));
            var reservationTime = reservation.ReservationTime;
            var guestCount = reservation.GuestCount;
            var restaurantName = reservation.RestaurantName ?? "Nhà hàng";
            var specialRequests = reservation.SpecialRequests;
            var status = reservation.Status == "Pending" ? "Đang chờ xác nhận" : 
                        reservation.Status == "Confirmed" ? "Đã xác nhận" : 
                        reservation.Status;

            return $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset='utf-8'>
                    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                    <style>
                        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; background: #f4f4f4; }}
                        .email-container {{ max-width: 600px; margin: 20px auto; background: #ffffff; border-radius: 10px; overflow: hidden; box-shadow: 0 0 20px rgba(0,0,0,0.1); }}
                        .header {{ background: linear-gradient(135deg, #0a2d4d, #c5a47e); color: white; padding: 40px 30px; text-align: center; }}
                        .header h1 {{ margin: 0 0 10px 0; font-size: 28px; font-weight: 700; }}
                        .header p {{ margin: 0; font-size: 16px; opacity: 0.9; }}
                        .content {{ padding: 30px; }}
                        .greeting {{ font-size: 18px; margin-bottom: 20px; color: #0a2d4d; }}
                        .confirmation-badge {{ background: #f0f7ff; border-left: 4px solid #0077be; padding: 20px; margin: 20px 0; border-radius: 5px; }}
                        .confirmation-code {{ font-size: 24px; font-weight: 700; color: #0077be; letter-spacing: 2px; margin-top: 10px; }}
                        .section-title {{ font-size: 18px; font-weight: 700; color: #0a2d4d; margin: 25px 0 15px 0; padding-bottom: 10px; border-bottom: 2px solid #c5a47e; }}
                        .detail-row {{ display: flex; justify-content: space-between; padding: 12px 0; border-bottom: 1px solid #e0e0e0; }}
                        .detail-label {{ font-weight: 600; color: #555; }}
                        .detail-value {{ color: #333; }}
                        .info-box {{ background: #f9f9f9; padding: 20px; border-radius: 5px; margin: 15px 0; border-left: 4px solid #c5a47e; }}
                        .footer {{ background: #f9f9f9; padding: 30px; text-align: center; color: #666; font-size: 14px; }}
                        .contact-info p {{ margin: 5px 0; }}
                    </style>
                </head>
                <body>
                    <div class='email-container'>
                        <div class='header'>
                            <h1>🍽️ Manchester Luxury Resort</h1>
                            <p>Xác nhận đặt chỗ nhà hàng</p>
                        </div>
                        <div class='content'>
                            <div class='greeting'>
                                Kính chào <strong>{customerName}</strong>,
                            </div>
                            <p>Cảm ơn bạn đã đặt chỗ tại <strong>{restaurantName}</strong> của Manchester Luxury Resort!</p>
                            <div class='confirmation-badge'>
                                <p style='margin: 0 0 10px 0;'><strong>Mã đặt chỗ:</strong></p>
                                <div class='confirmation-code'>{reservationCode}</div>
                            </div>
                            <div class='section-title'>📋 Chi tiết đặt chỗ</div>
                            <div class='detail-row'>
                                <span class='detail-label'>Nhà hàng:</span>
                                <span class='detail-value'>{restaurantName}</span>
                            </div>
                            <div class='detail-row'>
                                <span class='detail-label'>Ngày đặt:</span>
                                <span class='detail-value'>{reservationDate}</span>
                            </div>
                            <div class='detail-row'>
                                <span class='detail-label'>Giờ đặt:</span>
                                <span class='detail-value'>{reservationTime}</span>
                            </div>
                            <div class='detail-row'>
                                <span class='detail-label'>Số người:</span>
                                <span class='detail-value'>{guestCount} người</span>
                            </div>
                            <div class='detail-row'>
                                <span class='detail-label'>Trạng thái:</span>
                                <span class='detail-value'>{status}</span>
                            </div>
                            {(string.IsNullOrWhiteSpace(specialRequests) ? "" : $@"
                            <div class='section-title'>💬 Yêu cầu đặc biệt</div>
                            <div class='info-box'>
                                <p>{specialRequests}</p>
                            </div>")}
                            <div class='section-title'>ℹ️ Thông tin quan trọng</div>
                            <div class='info-box'>
                                <p><strong>✓ Xác nhận:</strong> Nhà hàng sẽ liên hệ với bạn để xác nhận lại trước ngày đặt chỗ</p>
                                <p><strong>✓ Thời gian:</strong> Vui lòng đến đúng giờ đã đặt. Nếu muốn thay đổi, vui lòng liên hệ sớm</p>
                                <p><strong>✓ Hủy đặt chỗ:</strong> Miễn phí hủy trước 2 giờ</p>
                            </div>
                        </div>
                        <div class='footer'>
                            <p><strong>Manchester Luxury Resort</strong></p>
                            <div class='contact-info'>
                                <p>📍 Bãi Dài, Cam Ranh, Khánh Hòa, Việt Nam</p>
                                <p>📞 (+84) 123 456 789</p>
                                <p>✉️ contact@manchesterluxury.com</p>
                            </div>
                            <p style='margin-top: 20px; font-size: 12px; color: #999;'>
                                Email này được gửi tự động. Vui lòng không trả lời email này.<br>
                                Nếu có thắc mắc, vui lòng liên hệ với chúng tôi qua số điện thoại hoặc email trên.
                            </p>
                        </div>
                    </div>
                </body>
                </html>";
        }

        private string CreateWaterActivityBookingEmailBody(WaterActivityBooking booking)
        {
            var confirmationCode = booking.ConfirmationCode ?? $"WAT-{booking.Id:D6}";
            var customerName = booking.CustomerName ?? "Quý khách";
            var activityDate = booking.ActivityDate.ToString("dddd, dd/MM/yyyy", new System.Globalization.CultureInfo("vi-VN"));
            var activityTime = booking.ActivityTime;
            var guests = booking.Guests;
            var activityName = booking.ActivityName ?? "Hoạt động biển";
            var notes = booking.Notes;
            var totalAmount = booking.TotalAmount.ToString("N0");
            var discountAmount = booking.DiscountAmount > 0 ? booking.DiscountAmount.ToString("N0") : "0";
            var subtotal = (booking.TotalAmount + booking.DiscountAmount).ToString("N0");
            var discountCode = booking.DiscountCode;

            return $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset='utf-8'>
                    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                    <style>
                        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; background: #f4f4f4; }}
                        .email-container {{ max-width: 600px; margin: 20px auto; background: #ffffff; border-radius: 10px; overflow: hidden; box-shadow: 0 0 20px rgba(0,0,0,0.1); }}
                        .header {{ background: linear-gradient(135deg, #0077be, #00a8cc); color: white; padding: 40px 30px; text-align: center; }}
                        .header h1 {{ margin: 0 0 10px 0; font-size: 28px; font-weight: 700; }}
                        .header p {{ margin: 0; font-size: 16px; opacity: 0.9; }}
                        .content {{ padding: 30px; }}
                        .greeting {{ font-size: 18px; margin-bottom: 20px; color: #003d5c; }}
                        .confirmation-badge {{ background: #e0f2fe; border-left: 4px solid #0077be; padding: 20px; margin: 20px 0; border-radius: 5px; }}
                        .confirmation-code {{ font-size: 24px; font-weight: 700; color: #0077be; letter-spacing: 2px; margin-top: 10px; }}
                        .section-title {{ font-size: 18px; font-weight: 700; color: #003d5c; margin: 25px 0 15px 0; padding-bottom: 10px; border-bottom: 2px solid #00a8cc; }}
                        .detail-row {{ display: flex; justify-content: space-between; padding: 12px 0; border-bottom: 1px solid #e0e0e0; }}
                        .detail-label {{ font-weight: 600; color: #555; }}
                        .detail-value {{ color: #333; }}
                        .info-box {{ background: #f9f9f9; padding: 20px; border-radius: 5px; margin: 15px 0; border-left: 4px solid #00a8cc; }}
                        .total-section {{ background: #e0f2fe; padding: 20px; border-radius: 5px; margin: 20px 0; }}
                        .total-row {{ display: flex; justify-content: space-between; font-size: 18px; font-weight: 700; color: #003d5c; }}
                        .footer {{ background: #f9f9f9; padding: 30px; text-align: center; color: #666; font-size: 14px; }}
                        .contact-info p {{ margin: 5px 0; }}
                    </style>
                </head>
                <body>
                    <div class='email-container'>
                        <div class='header'>
                            <h1>🌊 Manchester Luxury Resort</h1>
                            <p>Xác nhận đăng ký hoạt động biển</p>
                        </div>
                        <div class='content'>
                            <div class='greeting'>
                                Kính chào <strong>{customerName}</strong>,
                            </div>
                            <p>Cảm ơn bạn đã đăng ký tham gia <strong>{activityName}</strong> tại Manchester Luxury Resort!</p>
                            <div class='confirmation-badge'>
                                <p style='margin: 0 0 10px 0;'><strong>Mã đăng ký:</strong></p>
                                <div class='confirmation-code'>{confirmationCode}</div>
                            </div>
                            <div class='section-title'>📋 Chi tiết đăng ký</div>
                            <div class='detail-row'>
                                <span class='detail-label'>Hoạt động:</span>
                                <span class='detail-value'>{activityName}</span>
                            </div>
                            <div class='detail-row'>
                                <span class='detail-label'>Ngày tham gia:</span>
                                <span class='detail-value'>{activityDate}</span>
                            </div>
                            <div class='detail-row'>
                                <span class='detail-label'>Giờ bắt đầu:</span>
                                <span class='detail-value'>{activityTime}</span>
                            </div>
                            <div class='detail-row'>
                                <span class='detail-label'>Số người:</span>
                                <span class='detail-value'>{guests} người</span>
                            </div>
                            {(string.IsNullOrWhiteSpace(notes) ? "" : $@"
                            <div class='section-title'>💬 Ghi chú</div>
                            <div class='info-box'>
                                <p>{notes}</p>
                            </div>")}
                            <div class='section-title'>💰 Chi phí</div>
                            <div class='detail-row'>
                                <span class='detail-label'>Tạm tính:</span>
                                <span class='detail-value'>{subtotal} VNĐ</span>
                            </div>
                            {(discountAmount != "0" ? $@"
                            <div class='detail-row'>
                                <span class='detail-label'>Giảm giá{(string.IsNullOrWhiteSpace(discountCode) ? "" : $" (Mã: {discountCode})")}:</span>
                                <span class='detail-value' style='color: #10b981;'>-{discountAmount} VNĐ</span>
                            </div>" : "")}
                            <div class='total-section'>
                                <div class='total-row'>
                                    <span>Tổng cộng:</span>
                                    <span>{totalAmount} VNĐ</span>
                                </div>
                            </div>
                            <div class='section-title'>ℹ️ Thông tin quan trọng</div>
                            <div class='info-box'>
                                <p><strong>✓ Xác nhận:</strong> Bộ phận Beach Club sẽ liên hệ với bạn sớm nhất để xác nhận và hướng dẫn chi tiết</p>
                                <p><strong>✓ Thanh toán:</strong> Thanh toán tại Beach Club khi tham gia hoạt động</p>
                                <p><strong>✓ Thời gian:</strong> Vui lòng đến đúng giờ đã đăng ký tại Beach Club</p>
                                <p><strong>✓ Hủy đăng ký:</strong> Miễn phí hủy trước 24 giờ</p>
                            </div>
                        </div>
                        <div class='footer'>
                            <p><strong>Manchester Luxury Resort</strong></p>
                            <div class='contact-info'>
                                <p>📍 Bãi Dài, Cam Ranh, Khánh Hòa, Việt Nam</p>
                                <p>📞 (+84) 123 456 789</p>
                                <p>✉️ contact@manchesterluxury.com</p>
                            </div>
                            <p style='margin-top: 20px; font-size: 12px; color: #999;'>
                                Email này được gửi tự động. Vui lòng không trả lời email này.<br>
                                Nếu có thắc mắc, vui lòng liên hệ với chúng tôi qua số điện thoại hoặc email trên.
                            </p>
                        </div>
                    </div>
                </body>
                </html>";
        }
    }
}
