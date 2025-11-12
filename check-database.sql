-- Script kiểm tra database có tồn tại không
-- Chạy script này trong SSMS

USE [master]
GO

PRINT 'Kiểm tra database LuxuryResortDB...'
PRINT ''

IF EXISTS (SELECT * FROM sys.databases WHERE name = 'LuxuryResortDB')
BEGIN
    SELECT 
        name AS DatabaseName,
        state_desc AS State,
        user_access_desc AS UserAccess,
        create_date AS CreatedDate
    FROM sys.databases
    WHERE name = 'LuxuryResortDB'
    
    PRINT '✅ Database LuxuryResortDB ĐÃ TỒN TẠI'
END
ELSE
BEGIN
    PRINT '❌ Database LuxuryResortDB CHƯA TỒN TẠI'
    PRINT ''
    PRINT 'Bạn cần chạy script create-database-manual.sql trong SSMS'
    PRINT 'Kết nối bằng Windows Authentication (Admin)'
END
GO

-- Liệt kê tất cả databases
PRINT ''
PRINT 'Danh sách tất cả databases:'
SELECT name AS DatabaseName, state_desc AS State
FROM sys.databases
ORDER BY name
GO

