# Script để migrate database lên Azure SQL Database
# Chạy script này sau khi đã cấu hình connection string

Write-Host "=== MIGRATE DATABASE TO AZURE SQL ===" -ForegroundColor Green

# 1. Tạo migration mới
Write-Host "1. Tạo migration mới..." -ForegroundColor Yellow
dotnet ef migrations add InitialCreateCloud

# 2. Xóa database cũ (nếu có)
Write-Host "2. Xóa database cũ..." -ForegroundColor Yellow
dotnet ef database drop --force

# 3. Tạo database mới trên Azure
Write-Host "3. Tạo database mới trên Azure..." -ForegroundColor Yellow
dotnet ef database update

# 4. Seed data
Write-Host "4. Chạy seed data..." -ForegroundColor Yellow
dotnet run

Write-Host "=== HOÀN THÀNH MIGRATE ===" -ForegroundColor Green
Write-Host "Database đã được migrate lên Azure SQL Database!" -ForegroundColor Cyan
