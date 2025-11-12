-- Script để fix user MLX và cấp quyền truy cập database
-- Chạy script này khi đã kết nối SSMS bằng Windows Authentication

USE [master]
GO

-- Kiểm tra xem login MLX có tồn tại không
IF NOT EXISTS (SELECT * FROM sys.server_principals WHERE name = 'MLX')
BEGIN
    -- Tạo login MLX nếu chưa có
    CREATE LOGIN [MLX] WITH PASSWORD = 'MLX@123',
        DEFAULT_DATABASE = [LuxuryResortDB],
        CHECK_EXPIRATION = OFF,
        CHECK_POLICY = OFF
    PRINT 'Đã tạo login MLX'
END
ELSE
BEGIN
    -- Đổi password nếu login đã tồn tại
    ALTER LOGIN [MLX] WITH PASSWORD = 'MLX@123'
    PRINT 'Đã cập nhật password cho login MLX'
END
GO

-- Bật Mixed Mode Authentication (nếu chưa bật)
-- Chạy lệnh này và restart SQL Server service nếu cần
-- EXEC xp_instance_regwrite N'HKEY_LOCAL_MACHINE', N'Software\Microsoft\MSSQLServer\MSSQLServer', N'LoginMode', REG_DWORD, 2
-- GO

-- Đổi default database tạm thời về master để tránh lỗi khi database chưa tồn tại
ALTER LOGIN [MLX] WITH DEFAULT_DATABASE = [master]
GO

-- Kiểm tra xem database LuxuryResortDB có tồn tại không
IF EXISTS (SELECT * FROM sys.databases WHERE name = 'LuxuryResortDB')
BEGIN
    USE [LuxuryResortDB]
    GO
    
    -- Xóa user cũ nếu tồn tại (để tạo lại)
    IF EXISTS (SELECT * FROM sys.database_principals WHERE name = 'MLX')
    BEGIN
        -- Xóa user khỏi các roles trước
        ALTER ROLE [db_owner] DROP MEMBER [MLX]
        DROP USER [MLX]
        PRINT 'Đã xóa user MLX cũ'
    END
    
    -- Tạo user mới trong database
    CREATE USER [MLX] FOR LOGIN [MLX]
    PRINT 'Đã tạo user MLX trong database LuxuryResortDB'
    
    -- Cấp quyền db_owner cho user MLX (quyền đầy đủ)
    ALTER ROLE [db_owner] ADD MEMBER [MLX]
    PRINT 'Đã cấp quyền db_owner cho user MLX'
    
    -- Đổi default database về LuxuryResortDB
    USE [master]
    GO
    ALTER LOGIN [MLX] WITH DEFAULT_DATABASE = [LuxuryResortDB]
    GO
    
    PRINT 'Đã đổi default database về LuxuryResortDB'
END
ELSE
BEGIN
    PRINT 'CẢNH BÁO: Database LuxuryResortDB không tồn tại!'
    PRINT 'Bạn cần:'
    PRINT '1. Chạy migration: dotnet ef database update'
    PRINT '2. Hoặc tạo database thủ công'
    PRINT ''
    PRINT 'Tạm thời đang giữ default database = master'
END
GO

-- Kiểm tra quyền trong database LuxuryResortDB
IF EXISTS (SELECT * FROM sys.databases WHERE name = 'LuxuryResortDB')
BEGIN
    USE [LuxuryResortDB]
    GO
    
    PRINT '=== KIỂM TRA QUYỀN USER MLX ==='
    SELECT 
        p.name AS LoginName,
        dp.name AS DatabaseUser,
        dp.type_desc AS UserType,
        r.name AS RoleName
    FROM sys.database_role_members rm
    INNER JOIN sys.database_principals r ON rm.role_principal_id = r.principal_id
    INNER JOIN sys.database_principals dp ON rm.member_principal_id = dp.principal_id
    LEFT JOIN sys.server_principals p ON dp.sid = p.sid
    WHERE dp.name = 'MLX'
    
    IF @@ROWCOUNT = 0
    BEGIN
        PRINT 'CẢNH BÁO: User MLX chưa có quyền trong database!'
    END
END
GO

USE [master]
GO

PRINT ''
PRINT '=== HOÀN THÀNH ==='
PRINT 'Bây giờ thử kết nối lại bằng SQL Server Authentication với:'
PRINT '  Server: KHUONGNE\SQLEXPRESS'
PRINT '  Authentication: SQL Server Authentication'
PRINT '  Login: MLX'
PRINT '  Password: MLX@123'
PRINT '  Database: LuxuryResortDB (hoặc để trống để dùng default)'
GO

