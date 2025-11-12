-- Script hoàn chỉnh để fix database và user MLX
-- Chạy script này khi đã kết nối SSMS bằng Windows Authentication (như Admin)

USE [master]
GO

PRINT '========================================'
PRINT 'FIX DATABASE VÀ USER MLX'
PRINT '========================================'
GO

-- Bước 1: Kiểm tra và tạo login MLX
PRINT ''
PRINT 'Bước 1: Kiểm tra login MLX...'

IF NOT EXISTS (SELECT * FROM sys.server_principals WHERE name = 'MLX')
BEGIN
    CREATE LOGIN [MLX] WITH PASSWORD = 'MLX@123',
        DEFAULT_DATABASE = [master],
        CHECK_EXPIRATION = OFF,
        CHECK_POLICY = OFF
    PRINT '✅ Đã tạo login MLX'
END
ELSE
BEGIN
    ALTER LOGIN [MLX] WITH PASSWORD = 'MLX@123', DEFAULT_DATABASE = [master]
    PRINT '✅ Đã cập nhật login MLX'
END
GO

-- Bước 2: Kiểm tra database LuxuryResortDB
PRINT ''
PRINT 'Bước 2: Kiểm tra database LuxuryResortDB...'

IF EXISTS (SELECT * FROM sys.databases WHERE name = 'LuxuryResortDB')
BEGIN
    PRINT '✅ Database LuxuryResortDB đã tồn tại'
    
    -- Kiểm tra trạng thái database
    DECLARE @dbState NVARCHAR(60)
    SELECT @dbState = state_desc FROM sys.databases WHERE name = 'LuxuryResortDB'
    PRINT '   Trạng thái: ' + @dbState
    
    -- Set ONLINE nếu OFFLINE
    IF @dbState = 'OFFLINE'
    BEGIN
        ALTER DATABASE [LuxuryResortDB] SET ONLINE
        PRINT '✅ Đã set database ONLINE'
    END
    
    -- Set MULTI_USER
    ALTER DATABASE [LuxuryResortDB] SET MULTI_USER
    PRINT '✅ Đã set database thành MULTI_USER'
END
ELSE
BEGIN
    PRINT '❌ Database LuxuryResortDB CHƯA TỒN TẠI'
    PRINT '   Bạn cần chạy migration để tạo database:'
    PRINT '   dotnet ef database update'
    PRINT ''
    PRINT '   Hoặc tạo database thủ công bằng lệnh:'
    PRINT '   CREATE DATABASE LuxuryResortDB'
END
GO

-- Bước 3: Tạo user MLX trong database (nếu database tồn tại)
IF EXISTS (SELECT * FROM sys.databases WHERE name = 'LuxuryResortDB')
BEGIN
    PRINT ''
    PRINT 'Bước 3: Tạo user MLX trong database...'
    
    USE [LuxuryResortDB]
    GO
    
    -- Xóa user cũ nếu tồn tại (để tạo lại)
    IF EXISTS (SELECT * FROM sys.database_principals WHERE name = 'MLX')
    BEGIN
        -- Xóa khỏi roles trước
        IF IS_ROLEMEMBER('db_owner', 'MLX') = 1
        BEGIN
            ALTER ROLE [db_owner] DROP MEMBER [MLX]
        END
        
        DROP USER [MLX]
        PRINT '   Đã xóa user MLX cũ'
    END
    
    -- Tạo user mới
    CREATE USER [MLX] FOR LOGIN [MLX]
    PRINT '✅ Đã tạo user MLX trong database'
    
    -- Cấp quyền db_owner (quyền đầy đủ)
    ALTER ROLE [db_owner] ADD MEMBER [MLX]
    PRINT '✅ Đã cấp quyền db_owner cho user MLX'
    
    -- Cấp quyền CONNECT
    GRANT CONNECT TO [MLX]
    PRINT '✅ Đã cấp quyền CONNECT cho user MLX'
    
    -- Đổi default database của login về LuxuryResortDB
    USE [master]
    GO
    ALTER LOGIN [MLX] WITH DEFAULT_DATABASE = [LuxuryResortDB]
    PRINT '✅ Đã đổi default database của login MLX về LuxuryResortDB'
END
GO

-- Bước 4: Kiểm tra kết quả
PRINT ''
PRINT 'Bước 4: Kiểm tra kết quả...'

IF EXISTS (SELECT * FROM sys.databases WHERE name = 'LuxuryResortDB')
BEGIN
    USE [LuxuryResortDB]
    GO
    
    PRINT 'Kiểm tra user và quyền trong database:'
    SELECT 
        dp.name AS DatabaseUser,
        r.name AS RoleName
    FROM sys.database_role_members rm
    INNER JOIN sys.database_principals r ON rm.role_principal_id = r.principal_id
    INNER JOIN sys.database_principals dp ON rm.member_principal_id = dp.principal_id
    WHERE dp.name = 'MLX'
    
    IF @@ROWCOUNT = 0
    BEGIN
        PRINT '⚠️ CẢNH BÁO: User MLX chưa có quyền trong database!'
    END
    ELSE
    BEGIN
        PRINT '✅ User MLX đã có quyền trong database'
    END
END

USE [master]
GO

PRINT ''
PRINT '========================================'
PRINT 'HOÀN THÀNH'
PRINT '========================================'
PRINT ''
PRINT 'Bây giờ bạn có thể:'
PRINT '1. Kết nối SSMS bằng SQL Server Authentication:'
PRINT '   - Server: KHUONGNE\SQLEXPRESS'
PRINT '   - Login: MLX'
PRINT '   - Password: MLX@123'
PRINT ''
PRINT '2. Nếu database chưa tồn tại, chạy migration:'
PRINT '   cd LuxuryResort'
PRINT '   dotnet ef database update'
PRINT ''
GO

