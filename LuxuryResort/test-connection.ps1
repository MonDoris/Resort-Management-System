# Script test kết nối database
param(
    [string]$ConnectionString = ""
)

Write-Host "=== TEST DATABASE CONNECTION ===" -ForegroundColor Green

if ([string]::IsNullOrEmpty($ConnectionString)) {
    $ConnectionString = "Server=tcp:YOUR_SERVER_NAME.database.windows.net,1433;Initial Catalog=LuxuryResortDB;Persist Security Info=False;User ID=luxuryresortadmin;Password=YOUR_PASSWORD;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"
    Write-Host "Sử dụng connection string mặc định. Hãy cập nhật thông tin thực tế!" -ForegroundColor Yellow
}

Write-Host "Connection String: $($ConnectionString.Substring(0, [Math]::Min(50, $ConnectionString.Length)))..." -ForegroundColor Cyan

# Test kết nối bằng dotnet ef
Write-Host "`n1. Test kết nối database..." -ForegroundColor Yellow
try {
    $result = dotnet ef database update --dry-run 2>&1
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✅ Kết nối database thành công!" -ForegroundColor Green
    } else {
        Write-Host "❌ Lỗi kết nối database:" -ForegroundColor Red
        Write-Host $result -ForegroundColor Red
    }
} catch {
    Write-Host "❌ Lỗi: $($_.Exception.Message)" -ForegroundColor Red
}

# Test build project
Write-Host "`n2. Test build project..." -ForegroundColor Yellow
try {
    $buildResult = dotnet build 2>&1
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✅ Build project thành công!" -ForegroundColor Green
    } else {
        Write-Host "❌ Lỗi build:" -ForegroundColor Red
        Write-Host $buildResult -ForegroundColor Red
    }
} catch {
    Write-Host "❌ Lỗi build: $($_.Exception.Message)" -ForegroundColor Red
}

# Test run application
Write-Host "`n3. Test chạy ứng dụng..." -ForegroundColor Yellow
Write-Host "Chạy: dotnet run" -ForegroundColor Cyan
Write-Host "Truy cập: http://localhost:5000" -ForegroundColor Cyan

Write-Host "`n=== HOÀN THÀNH TEST ===" -ForegroundColor Green
