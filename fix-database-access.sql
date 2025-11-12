-- Script kiểm tra và fix database LuxuryResortDB không accessible
-- Chạy script này khi đã kết nối SSMS bằng Windows Authentication

USE [master]
GO

PRINT '=== KIỂM TRA TRẠNG THÁI DATABASE ==='
GO

-- Kiểm tra xem database có tồn tại không
IF EXISTS (SELECT * FROM sys.databases WHERE name = 'LuxuryResortDB')
BEGIN
    -- Lấy thông tin trạng thái database
    SELECT 
        name AS DatabaseName,
        state_desc AS State,
        user_access_desc AS UserAccess,
        is_read_only AS IsReadOnly,
        recovery_model_desc AS RecoveryModel
    FROM sys.databases
    WHERE name = 'LuxuryResortDB'
    
    DECLARE @dbState NVARCHAR(60)
    SELECT @dbState = state_desc FROM sys.databases WHERE name = 'LuxuryResortDB'
    
    PRINT 'Trạng thái database: ' + @dbState
    
    -- Nếu database bị OFFLINE, set nó ONLINE
    IF @dbState = 'OFFLINE'
    BEGIN
        PRINT 'Database đang OFFLINE, đang set ONLINE...'
        ALTER DATABASE [LuxuryResortDB] SET ONLINE
        PRINT 'Đã set database ONLINE'
    END
    
    -- Nếu database bị SUSPECT, thử set SINGLE_USER mode và sửa
    IF @dbState = 'SUSPECT'
    BEGIN
        PRINT 'Database đang SUSPECT, đang thử fix...'
        EXEC sp_resetstatus 'LuxuryResortDB'
        
        ALTER DATABASE [LuxuryResortDB] SET EMERGENCY
        ALTER DATABASE [LuxuryResortDB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE
        
        DBCC CHECKDB('LuxuryResortDB', REPAIR_ALLOW_DATA_LOSS)
        
        ALTER DATABASE [LuxuryResortDB] SET MULTI_USER
        ALTER DATABASE [LuxuryResortDB] SET ONLINE
        
        PRINT 'Đã fix database SUSPECT'
    END
    
    -- Đảm bảo database cho phép MULTI_USER access
    ALTER DATABASE [LuxuryResortDB] SET MULTI_USER
    PRINT 'Đã set database thành MULTI_USER'
END
ELSE
BEGIN
    PRINT '❌ Database LuxuryResortDB không tồn tại!'
    PRINT 'Bạn cần tạo database bằng cách:'
    PRINT '1. Chạy migration: dotnet ef database update'
    PRINT '2. Hoặc tạo database thủ công'
END
GO

-- Tạo user và cấp quyền (chạy trong batch riêng)
IF EXISTS (SELECT * FROM sys.databases WHERE name = 'LuxuryResortDB')
BEGIN
    USE [LuxuryResortDB]
    GO
    
    -- Tạo user MLX nếu chưa có
    IF NOT EXISTS (SELECT * FROM sys.database_principals WHERE name = 'MLX')
    BEGIN
        CREATE USER [MLX] FOR LOGIN [MLX]
        PRINT 'Đã tạo user MLX trong database'
    END
    
    -- Cấp quyền db_owner (bỏ qua nếu đã có)
    IF IS_ROLEMEMBER('db_owner', 'MLX') = 0
    BEGIN
        ALTER ROLE [db_owner] ADD MEMBER [MLX]
        PRINT 'Đã cấp quyền db_owner cho user MLX'
    END
    
    -- Cấp quyền connect
    IF HAS_PERMS_BY_NAME('MLX', 'USER', 'CONNECT') = 0
    BEGIN
        GRANT CONNECT TO [MLX]
        PRINT 'Đã cấp quyền CONNECT cho user MLX'
    END
END
GO

-- Kiểm tra lại trạng thái
USE [master]
GO

PRINT ''
PRINT '=== KIỂM TRA LẠI TRẠNG THÁI ==='
IF EXISTS (SELECT * FROM sys.databases WHERE name = 'LuxuryResortDB')
BEGIN
    SELECT 
        name AS DatabaseName,
        state_desc AS State,
        user_access_desc AS UserAccess,
        CASE WHEN is_read_only = 1 THEN 'Yes' ELSE 'No' END AS IsReadOnly
    FROM sys.databases
    WHERE name = 'LuxuryResortDB'
    
    PRINT ''
    PRINT '✅ Database đã sẵn sàng! Thử refresh lại trong Object Explorer'
END
ELSE
BEGIN
    PRINT '❌ Database vẫn chưa tồn tại'
END
GO

PRINT ''
PRINT '=== HƯỚNG DẪN ==='
PRINT '1. Right-click vào "Databases" trong Object Explorer'
PRINT '2. Chọn "Refresh"'
PRINT '3. Thử mở lại database LuxuryResortDB'
GO
