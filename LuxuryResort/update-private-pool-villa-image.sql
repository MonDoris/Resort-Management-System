-- Script để cập nhật hình ảnh cho Private Pool Villa
-- Chạy script này trong SQL Server Management Studio

USE LuxuryResortDB;
GO

UPDATE Rooms
SET ImageUrl = '/lib/Private Pool Villa.png'
WHERE Type = 'Private Pool Villa';
GO

PRINT 'Đã cập nhật ImageUrl cho Private Pool Villa thành công!';
GO







