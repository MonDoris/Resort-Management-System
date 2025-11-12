using LuxuryResort.Libraries;
using LuxuryResort.Models.Vnpay;

namespace LuxuryResort.Services.Vnpay
{
    public class VnPayService : IVnPayService
    {
        private readonly IConfiguration _configuration;

        public VnPayService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string CreatePaymentUrl(PaymentInformationModel model, HttpContext context)
        {
            var timeZoneById = TimeZoneInfo.FindSystemTimeZoneById(_configuration["TimeZoneId"]);
            var timeNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZoneById);
            // Use our BookingId as vnp_TxnRef so we can reliably identify the booking on callback
            var pay = new VnPayLibrary();
            // Build callback URL dynamically from current host/port to avoid wrong localhost port
            var currentHost = context?.Request?.Host.ToString();
            var currentScheme = context?.Request?.Scheme;
            var dynamicCallback = !string.IsNullOrWhiteSpace(currentHost)
                ? $"{currentScheme}://{currentHost}/Booking/PaymentCallbackVnpay"
                : null;
            var urlCallBack = dynamicCallback ?? _configuration["Vnpay:PaymentBackReturnUrl"]; // fallback to config

            pay.AddRequestData("vnp_Version", _configuration["Vnpay:Version"]);
            pay.AddRequestData("vnp_Command", _configuration["Vnpay:Command"]);
            pay.AddRequestData("vnp_TmnCode", _configuration["Vnpay:TmnCode"]);
            // VNPay yêu cầu số tiền tính bằng đồng (VND), KHÔNG nhân 100
            // VD: 25,000,000 VND -> gửi "25000000"
            pay.AddRequestData("vnp_Amount", ((long)Math.Round(model.Amount)).ToString());
            pay.AddRequestData("vnp_CreateDate", timeNow.ToString("yyyyMMddHHmmss"));
            pay.AddRequestData("vnp_CurrCode", _configuration["Vnpay:CurrCode"]);
            pay.AddRequestData("vnp_IpAddr", pay.GetIpAddress(context));
            pay.AddRequestData("vnp_Locale", _configuration["Vnpay:Locale"]);
            pay.AddRequestData("vnp_OrderInfo", model.OrderDescription); // e.g. "Booking {id}"
            pay.AddRequestData("vnp_OrderType", model.OrderType);
            pay.AddRequestData("vnp_ReturnUrl", urlCallBack);
            pay.AddRequestData("vnp_TxnRef", model.BookingId.ToString());

            var paymentUrl =
                pay.CreateRequestUrl(_configuration["Vnpay:BaseUrl"], _configuration["Vnpay:HashSecret"]);

            return paymentUrl;
        }


        public PaymentResponseModel PaymentExecute(IQueryCollection collections)
        {
            var pay = new VnPayLibrary();
            var response = pay.GetFullResponseData(collections, _configuration["Vnpay:HashSecret"]);

            return response;
        }

    }
}
