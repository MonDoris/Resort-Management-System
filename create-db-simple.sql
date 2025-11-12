-- Script đơn giản nhất để tạo database
-- Copy và chạy đoạn này trong SSMS (New Query)

-- Tạo database
CREATE DATABASE [LuxuryResortDB]
GO

-- Sử dụng database mới
USE [LuxuryResortDB]
GO

-- Tạo login MLX
IF NOT EXISTS (SELECT * FROM sys.server_principals WHERE name = 'MLX')
BEGIN
    CREATE LOGIN [MLX] WITH PASSWORD = 'MLX@123',
        DEFAULT_DATABASE = [LuxuryResortDB],
        CHECK_EXPIRATION = OFF,
        CHECK_POLICY = OFF
END
GO

-- Tạo user MLX trong database
CREATE USER [MLX] FOR LOGIN [MLX]
GO

-- Cấp quyền db_owner
ALTER ROLE [db_owner] ADD MEMBER [MLX]
GO

-- Cấp quyền CONNECT
GRANT CONNECT TO [MLX]
GO

PRINT '✅ Hoàn thành! Database đã được tạo.'
GO

