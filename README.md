# 🏨 Manchester Luxury Resort Management System

A full-stack web application for managing a luxury resort, built with ASP.NET Core MVC. The system covers room booking, payments, spa, restaurant, water activities, promotions, and an AI-powered chatbox.

---

## 🛠 Tech Stack

- **Backend:** ASP.NET Core MVC (.NET 8), Entity Framework Core
- **Frontend:** Razor Views, Bootstrap, CSS3, JavaScript
- **Database:** SQL Server
- **Payment Gateway:** VNPay (sandbox)
- **AI Chatbox:** Integrated chat service with AI responses
- **Authentication:** ASP.NET Identity (custom login/forgot password)

---

## ✨ Features

- **Room Booking** — Browse, filter, and book rooms with real-time availability
- **Payment** — VNPay integration with sandbox support
- **Spa & Water Activities** — Book spa treatments and water activity packages
- **Restaurant Reservation** — Reserve tables with party type and guest count
- **Promotions & Welcome Wheel** — Spin-to-win promotion system
- **AI Chatbox** — Real-time chat assistant powered by AI
- **Background Music** — Ambient music player on resort pages
- **Admin Panel** — Manage bookings, rooms, users, and content
- **Forgot Password** — Email-based password reset flow

---

## 🚀 Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server (local or cloud)
- Visual Studio 2022 or VS Code

### Setup

1. **Clone the repository**
```bash
   git clone https://github.com/DreammakerIT/Resort-Management-System.git
   cd Resort-Management-System
```

2. **Configure `appsettings.json`**

   Update the connection string and any API keys:
```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=YOUR_SERVER;Database=LuxuryResort;..."
     }
   }
```

3. **Apply migrations**
```bash
   dotnet ef database update
```

4. **Run the application**
```bash
   dotnet run --project LuxuryResort
```

5. Open `https://localhost:5001` in your browser.

---

## 📁 Project Structure
LuxuryResort/
├──
Areas/
│ └──
Admin/
# Admin controllers & views
├──
Controllers/
# Main app controllers
├──
Models/
# Entity & view models
├──
Views/
# Razor view templates
├──
Services/
# Business logic & AI chat service
├──
Migrations/
# EF Core migrations
├──
wwwroot/
# Static assets (CSS, JS, images, media)
│ ├──
css/
│ ├──
js/
│ ├──
lib/
# Images & media files
│ └──
music/
└──
Program.cs
# App entry point & DI configuration
---

## 👥 Contributors

- **DreammakerIT** — [GitHub](https://github.com/DreammakerIT)

---

## 📄 License

This project is for academic/educational purposes.
