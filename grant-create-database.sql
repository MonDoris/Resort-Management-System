-- Script để cấp quyền CREATE DATABASE cho login MLX
-- Chạy script này khi đã kết nối SSMS bằng Windows Authentication (Admin)

USE [master]
GO

PRINT 'Cấp quyền CREATE DATABASE cho login MLX...'

-- Cấp quyền dbcreator (có thể tạo database)
ALTER SERVER ROLE [dbcreator] ADD MEMBER [MLX]
PRINT '✅ Đã cấp quyền dbcreator cho login MLX'

-- Hoặc cấp quyền sysadmin (quyền đầy đủ - không khuyến nghị cho production)
-- ALTER SERVER ROLE [sysadmin] ADD MEMBER [MLX]

-- Kiểm tra quyền
SELECT 
    p.name AS LoginName,
    r.name AS ServerRole
FROM sys.server_role_members rm
INNER JOIN sys.server_principals r ON rm.role_principal_id = r.principal_id
INNER JOIN sys.server_principals p ON rm.member_principal_id = p.principal_id
WHERE p.name = 'MLX'

GO
PRINT ''
PRINT '✅ Hoàn thành! Bây giờ user MLX có thể tạo database.'
PRINT 'Thử chạy lại: dotnet ef database update'
GO

