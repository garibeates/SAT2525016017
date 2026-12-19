USE [BlazorApp17];
GO
CREATE OR ALTER TRIGGER Giving.TR_Donation_Logs ON Giving.Donation AFTER INSERT, UPDATE, DELETE AS
BEGIN
 SET NOCOUNT ON;
 INSERT dbo.Logs_Trigger(TableName,Operation,OldValue,NewValue)
 SELECT N'Giving.Donation', CASE WHEN d.Id IS NULL THEN 'INSERT' WHEN i.Id IS NULL THEN 'DELETE' ELSE 'UPDATE' END,
 CASE WHEN d.Id IS NOT NULL THEN (SELECT d.Id,d.Status,d.Amount,d.Quantity FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) END,
 CASE WHEN i.Id IS NOT NULL THEN (SELECT i.Id,i.Status,i.Amount,i.Quantity FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) END
 FROM inserted i FULL JOIN deleted d ON d.Id=i.Id;
END;
GO
CREATE OR ALTER TRIGGER Giving.TR_Participation_Hours ON Giving.Participation AFTER INSERT, UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS (SELECT a.VolunteerId,p.Day FROM Giving.Participation p WITH (UPDLOCK,HOLDLOCK)
 JOIN Giving.Assignment a ON p.AssignmentId=a.Id GROUP BY a.VolunteerId,p.Day HAVING SUM(p.Hours)>24)
 THROW 51001,N'Günlük gönüllü çalışma saati 24 saati aşamaz.',1;
END;
GO

CREATE OR ALTER TRIGGER Giving.TR_VolunteerTeam_Logs ON Giving.VolunteerTeam AFTER INSERT,UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;
 INSERT dbo.Logs_Trigger(TableName,Operation,OldValue,NewValue)
 SELECT N'Giving.VolunteerTeam',CASE WHEN d.Id IS NULL THEN 'INSERT' WHEN i.Id IS NULL THEN 'DELETE' ELSE 'UPDATE' END,
 CASE WHEN d.Id IS NOT NULL THEN (SELECT d.Id,d.Name FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) END,
 CASE WHEN i.Id IS NOT NULL THEN (SELECT i.Id,i.Name FOR JSON PATH,WITHOUT_ARRAY_WRAPPER) END
 FROM inserted i FULL JOIN deleted d ON d.Id=i.Id;
END;
GO
