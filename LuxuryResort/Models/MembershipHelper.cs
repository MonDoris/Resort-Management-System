namespace LuxuryResort.Models
{
    public static class MembershipHelper
    {
        // Định nghĩa các mức chi tiêu cho từng hạng thành viên (VNĐ)
        private const decimal BronzeThreshold = 500_000m;        // Đồng: từ 500,000 VNĐ
        private const decimal SilverThreshold = 5_000_000m;      // Bạc: từ 5,000,000 VNĐ
        private const decimal GoldThreshold = 20_000_000m;       // Vàng: từ 20,000,000 VNĐ
        private const decimal DiamondThreshold = 100_000_000m;   // Kim cương: từ 100,000,000 VNĐ

        public enum MembershipTier
        {
            None,       // Không hạng: 0 - 500,000
            Bronze,     // Đồng: 500,000 - 5,000,000
            Silver,     // Bạc: 5,000,000 - 20,000,000
            Gold,       // Vàng: 20,000,000 - 100,000,000
            Diamond     // Kim cương: >= 100,000,000
        }

        public static MembershipTier GetMembershipTier(decimal totalSpent)
        {
            if (totalSpent < BronzeThreshold)
                return MembershipTier.None;
            else if (totalSpent < SilverThreshold)
                return MembershipTier.Bronze;
            else if (totalSpent < GoldThreshold)
                return MembershipTier.Silver;
            else if (totalSpent < DiamondThreshold)
                return MembershipTier.Gold;
            else
                return MembershipTier.Diamond;
        }

        public static string GetTierName(MembershipTier tier)
        {
            return tier switch
            {
                MembershipTier.None => "Chưa có hạng",
                MembershipTier.Bronze => "Hạng Đồng",
                MembershipTier.Silver => "Hạng Bạc",
                MembershipTier.Gold => "Hạng Vàng",
                MembershipTier.Diamond => "Hạng Kim Cương",
                _ => "Chưa có hạng"
            };
        }

        public static string GetTierIcon(MembershipTier tier)
        {
            return tier switch
            {
                MembershipTier.None => "fa-circle",
                MembershipTier.Bronze => "fa-coins",
                MembershipTier.Silver => "fa-medal",
                MembershipTier.Gold => "fa-trophy",
                MembershipTier.Diamond => "fa-gem",
                _ => "fa-circle"
            };
        }

        public static string GetTierCssClass(MembershipTier tier)
        {
            return tier switch
            {
                MembershipTier.None => "tier-none",
                MembershipTier.Bronze => "tier-bronze",
                MembershipTier.Silver => "tier-silver",
                MembershipTier.Gold => "tier-gold",
                MembershipTier.Diamond => "tier-diamond",
                _ => "tier-none"
            };
        }

        public static decimal GetNextTierThreshold(MembershipTier currentTier)
        {
            return currentTier switch
            {
                MembershipTier.None => BronzeThreshold,
                MembershipTier.Bronze => SilverThreshold,
                MembershipTier.Silver => GoldThreshold,
                MembershipTier.Gold => DiamondThreshold,
                MembershipTier.Diamond => decimal.MaxValue, // Đã đạt hạng cao nhất
                _ => BronzeThreshold
            };
        }

        public static string? GetNextTierName(MembershipTier currentTier)
        {
            return currentTier switch
            {
                MembershipTier.None => GetTierName(MembershipTier.Bronze),
                MembershipTier.Bronze => GetTierName(MembershipTier.Silver),
                MembershipTier.Silver => GetTierName(MembershipTier.Gold),
                MembershipTier.Gold => GetTierName(MembershipTier.Diamond),
                MembershipTier.Diamond => null, // Đã đạt hạng cao nhất
                _ => GetTierName(MembershipTier.Bronze)
            };
        }

        public static decimal GetAmountToNextTier(decimal totalSpent, MembershipTier currentTier)
        {
            if (currentTier == MembershipTier.Diamond)
                return 0; // Đã đạt hạng cao nhất

            decimal nextThreshold = GetNextTierThreshold(currentTier);
            decimal remaining = nextThreshold - totalSpent;
            return remaining > 0 ? remaining : 0;
        }

        public static decimal GetCurrentTierThreshold(MembershipTier currentTier)
        {
            return currentTier switch
            {
                MembershipTier.None => 0m,
                MembershipTier.Bronze => BronzeThreshold,
                MembershipTier.Silver => SilverThreshold,
                MembershipTier.Gold => GoldThreshold,
                MembershipTier.Diamond => DiamondThreshold,
                _ => 0m
            };
        }

        public static int GetProgressPercentage(decimal totalSpent, MembershipTier currentTier)
        {
            if (currentTier == MembershipTier.Diamond)
                return 100; // Đã đạt hạng cao nhất

            decimal currentThreshold = GetCurrentTierThreshold(currentTier);
            decimal nextThreshold = GetNextTierThreshold(currentTier);
            decimal range = nextThreshold - currentThreshold;
            
            if (range <= 0) return 0;

            decimal progress = totalSpent - currentThreshold;
            int percentage = (int)Math.Round((progress / range) * 100);
            
            return Math.Max(0, Math.Min(100, percentage));
        }

        public static List<string> GetTierBenefits(MembershipTier tier)
        {
            return tier switch
            {
                MembershipTier.None => new List<string>
                {
                    "Đăng ký tài khoản miễn phí",
                    "Xem thông tin phòng và dịch vụ",
                    "Đặt phòng trực tuyến",
                    "Nhận thông tin khuyến mãi qua email"
                },
                MembershipTier.Bronze => new List<string>
                {
                    "Tất cả ưu đãi hạng Không hạng",
                    "Giảm giá 2% cho đặt phòng",
                    "Ưu tiên xác nhận đặt phòng",
                    "Tích điểm cho mỗi đơn đặt phòng",
                    "Nhận thông tin khuyến mãi đặc biệt"
                },
                MembershipTier.Silver => new List<string>
                {
                    "Tất cả ưu đãi hạng Đồng",
                    "Giảm giá 5% cho đặt phòng",
                    "Miễn phí đón sân bay (1 lần/năm)",
                    "Tích điểm 1.2x so với hạng Đồng",
                    "Check-in sớm / Check-out muộn (có điều kiện)",
                    "Quà tặng chào mừng khi lưu trú"
                },
                MembershipTier.Gold => new List<string>
                {
                    "Tất cả ưu đãi hạng Bạc",
                    "Giảm giá 8% cho đặt phòng",
                    "Miễn phí đón sân bay (không giới hạn)",
                    "Tích điểm 1.5x so với hạng Bạc",
                    "Nâng cấp phòng miễn phí (có điều kiện)",
                    "Ưu tiên đặt bàn nhà hàng và Spa",
                    "Quà tặng đặc biệt sinh nhật",
                    "Phòng chờ VIP"
                },
                MembershipTier.Diamond => new List<string>
                {
                    "Tất cả ưu đãi hạng Vàng",
                    "Giảm giá 12% cho đặt phòng",
                    "Miễn phí đón sân bay VIP",
                    "Tích điểm 2x so với hạng Vàng",
                    "Nâng cấp phòng miễn phí (ưu tiên cao)",
                    "Butler service 24/7",
                    "Quà tặng cao cấp mỗi lần lưu trú",
                    "Phòng chờ VIP riêng biệt",
                    "Ưu tiên đặt tour và dịch vụ đặc biệt",
                    "Giảm giá 15% cho Spa và nhà hàng",
                    "Miễn phí hủy đặt phòng"
                },
                _ => new List<string>()
            };
        }

        public static (string Category, string DiscountType, decimal Value) GetTierUpgradeCoupon(MembershipTier newTier)
        {
            return newTier switch
            {
                MembershipTier.Bronze => ("booking", "percent", 5m), // 5% off booking cho hạng Đồng
                MembershipTier.Silver => ("booking", "percent", 8m), // 8% off booking cho hạng Bạc
                MembershipTier.Gold => ("booking", "percent", 12m), // 12% off booking cho hạng Vàng
                MembershipTier.Diamond => ("booking", "percent", 15m), // 15% off booking cho hạng Kim Cương
                _ => ("", "", 0m) // Không hạng không có coupon
            };
        }

        public static string GenerateTierUpgradeCode(MembershipTier tier, string userId)
        {
            var prefix = tier switch
            {
                MembershipTier.Bronze => "BRONZE",
                MembershipTier.Silver => "SILVER",
                MembershipTier.Gold => "GOLD",
                MembershipTier.Diamond => "DIAMOND",
                _ => "TIER"
            };
            var shortUserId = userId.Substring(0, Math.Min(6, userId.Length)).ToUpperInvariant();
            var random = Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
            return $"{prefix}-{shortUserId}-{random}";
        }
    }
}
