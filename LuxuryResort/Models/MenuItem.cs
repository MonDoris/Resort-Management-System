namespace LuxuryResort.Models
{
    public class MenuItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Category { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public bool IsSpecial { get; set; } = false; // Món đặc biệt trong tuần
    }

    public class MenuViewModel
    {
        public string RestaurantName { get; set; } = string.Empty;
        public string RestaurantType { get; set; } = string.Empty;
        public string? RestaurantDescription { get; set; }
        public string? RestaurantImage { get; set; }
        public List<MenuCategory> Categories { get; set; } = new List<MenuCategory>();
        public List<MenuItem> WeeklySpecials { get; set; } = new List<MenuItem>(); // Món đặc biệt trong tuần
    }

    public class MenuCategory
    {
        public string Name { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public List<MenuItem> Items { get; set; } = new List<MenuItem>();
    }
}

