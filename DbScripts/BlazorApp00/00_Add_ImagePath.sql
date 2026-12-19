USE [BlazorApp];
GO
IF COL_LENGTH('School.Student','ImagePath') IS NULL
 ALTER TABLE School.Student ADD ImagePath nvarchar(1024) NULL;
GO
