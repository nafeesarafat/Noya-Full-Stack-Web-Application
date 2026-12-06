/*
   Run this script in SQL Server Management Studio as a sysadmin (or another
   account allowed to create logins/users and databases).

   It fixes SQL Server error 4060 for the application's Windows account:
   PTSL-NAFIS\Nasir.
*/

USE [master];
GO

IF SUSER_ID(N'PTSL-NAFIS\Nasir') IS NULL
BEGIN
	CREATE LOGIN [PTSL-NAFIS\Nasir] FROM WINDOWS;
END;
GO

IF DB_ID(N'NewProjectAuthDb') IS NULL
BEGIN
	CREATE DATABASE [NewProjectAuthDb];
END;
GO

USE [NewProjectAuthDb];
GO

IF DATABASE_PRINCIPAL_ID(N'PTSL-NAFIS\Nasir') IS NULL
BEGIN
	CREATE USER [PTSL-NAFIS\Nasir]
		FOR LOGIN [PTSL-NAFIS\Nasir];
END;
GO

IF IS_ROLEMEMBER(N'db_owner', N'PTSL-NAFIS\Nasir') <> 1
BEGIN
	ALTER ROLE [db_owner] ADD MEMBER [PTSL-NAFIS\Nasir];
END;
GO