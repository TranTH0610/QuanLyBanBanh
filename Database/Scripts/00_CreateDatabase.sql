IF DB_ID(N'QuanLyBanBanh') IS NULL
BEGIN
    EXEC(N'CREATE DATABASE [QuanLyBanBanh]');
END;
GO

SELECT name, state_desc
FROM sys.databases
WHERE name = N'QuanLyBanBanh';
GO
