-- Script tạo database LuxuryResortDB thủ công
-- Chạy script này khi đã kết nối SSMS bằng Windows Authentication (Admin)

USE [master]
GO

PRINT '========================================'
PRINT 'TẠO DATABASE LuxuryResortDB'
PRINT '========================================'
GO

-- Kiểm tra và tạo database (dùng default settings)
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'LuxuryResortDB')
BEGIN
    CREATE DATABASE [LuxuryResortDB]
    PRINT '✅ Đã tạo database LuxuryResortDB'
END
ELSE
BEGIN
    PRINT 'Database LuxuryResortDB đã tồn tại'
END
GO

-- Kiểm tra trạng thái database
SELECT 
    name AS DatabaseName,
    state_desc AS State,
    user_access_desc AS UserAccess,
    recovery_model_desc AS RecoveryModel
FROM sys.databases
WHERE name = 'LuxuryResortDB'
GO

PRINT ''
PRINT '========================================'
PRINT 'TẠO USER MLX VÀ CẤP QUYỀN'
PRINT '========================================'
GO

-- Tạo login MLX nếu chưa có
IF NOT EXISTS (SELECT * FROM sys.server_principals WHERE name = 'MLX')
BEGIN
    CREATE LOGIN [MLX] WITH PASSWORD = 'MLX@123',
        DEFAULT_DATABASE = [LuxuryResortDB],
        CHECK_EXPIRATION = OFF,
        CHECK_POLICY = OFF
    PRINT '✅ Đã tạo login MLX'
END
ELSE
BEGIN
    ALTER LOGIN [MLX] WITH DEFAULT_DATABASE = [LuxuryResortDB]
    PRINT '✅ Đã cập nhật login MLX'
END
GO

-- Tạo user MLX trong database và cấp quyền
USE [LuxuryResortDB]
GO

IF NOT EXISTS (SELECT * FROM sys.database_principals WHERE name = 'MLX')
BEGIN
    CREATE USER [MLX] FOR LOGIN [MLX]
    PRINT '✅ Đã tạo user MLX trong database'
END

-- Cấp quyền db_owner (quyền đầy đủ)
IF IS_ROLEMEMBER('db_owner', 'MLX') = 0
BEGIN
    ALTER ROLE [db_owner] ADD MEMBER [MLX]
    PRINT '✅ Đã cấp quyền db_owner cho user MLX'
END

-- Cấp quyền CONNECT
GRANT CONNECT TO [MLX]
PRINT '✅ Đã cấp quyền CONNECT cho user MLX'
GO

USE [master]
GO

PRINT ''
PRINT '========================================'
PRINT 'HOÀN THÀNH'
PRINT '========================================'
PRINT ''
PRINT '✅ Database LuxuryResortDB đã được tạo!'
PRINT '✅ User MLX đã được tạo và cấp quyền!'
PRINT ''
PRINT 'Bây giờ chạy migration để tạo tables:'
PRINT '   dotnet ef database update'
GO

