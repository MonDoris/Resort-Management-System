# Script PowerShell để cập nhật ImageUrl cho Private Pool Villa
# Chạy script này trong PowerShell

# Thông tin kết nối database
$serverName = "KHUONGNE\SQLEXPRESS"
$databaseName = "LuxuryResortDB"
$connectionString = "Server=$serverName;Database=$databaseName;Integrated Security=True;TrustServerCertificate=True;"

# Query SQL để cập nhật
$query = @"
UPDATE Rooms
SET ImageUrl = '/lib/Private Pool Villa.png'
WHERE Type = 'Private Pool Villa';
"@

try {
    # Import SQL Server module
    Import-Module SqlServer -ErrorAction SilentlyContinue
    
    if (Get-Module -ListAvailable -Name SqlServer) {
        Write-Host "Đang kết nối đến database..." -ForegroundColor Yellow
        
        # Sử dụng Invoke-Sqlcmd nếu có
        Invoke-Sqlcmd -ServerInstance $serverName -Database $databaseName -Query $query -TrustServerCertificate
        
        Write-Host "Đã cập nhật ImageUrl cho Private Pool Villa thành công!" -ForegroundColor Green
    } else {
        Write-Host "Module SqlServer không được cài đặt." -ForegroundColor Red
        Write-Host "Vui lòng chạy script SQL trực tiếp trong SQL Server Management Studio:" -ForegroundColor Yellow
        Write-Host $query -ForegroundColor Cyan
    }
} catch {
    Write-Host "Lỗi: $_" -ForegroundColor Red
    Write-Host "`nVui lòng chạy script SQL trực tiếp trong SQL Server Management Studio:" -ForegroundColor Yellow
    Write-Host $query -ForegroundColor Cyan
}







