-- Script tạo database cho LuxuryResort
-- Chạy script này với user có quyền sysadmin (như sa)

-- 1. Tạo database nếu chưa tồn tại
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'LuxuryResortDB')
BEGIN
    CREATE DATABASE LuxuryResortDB;
    PRINT 'Database LuxuryResortDB đã được tạo thành công!';
END
ELSE
BEGIN
    PRINT 'Database LuxuryResortDB đã tồn tại.';
END
GO

-- 2. Sử dụng database vừa tạo
USE LuxuryResortDB;
GO

-- 3. Tạo login cho user MLX nếu chưa tồn tại
IF NOT EXISTS (SELECT * FROM sys.server_principals WHERE name = 'MLX')
BEGIN
    CREATE LOGIN [MLX] WITH PASSWORD = 'MLX@123';
    PRINT 'Login MLX đã được tạo thành công!';
END
ELSE
BEGIN
    PRINT 'Login MLX đã tồn tại.';
END
GO

-- 4. Tạo user trong database và gán quyền
IF NOT EXISTS (SELECT * FROM sys.database_principals WHERE name = 'MLX')
BEGIN
    CREATE USER [MLX] FOR LOGIN [MLX];
    PRINT 'User MLX đã được tạo trong database!';
END
GO

-- 5. Gán quyền cho user MLX
ALTER ROLE db_owner ADD MEMBER [MLX];
GO

PRINT 'Đã gán quyền db_owner cho user MLX!';
GO

PRINT 'Hoàn tất! Bây giờ bạn có thể chạy: dotnet ef database update';





