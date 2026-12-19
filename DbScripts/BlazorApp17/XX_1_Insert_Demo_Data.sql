USE [BlazorApp17];
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM Giving.VolunteerTeam)
BEGIN
 INSERT Giving.VolunteerTeam(Name,CreatedBy,CreatedDateTime) VALUES(N'Saha ekibi',N'Demo',GETDATE()),(N'Lojistik',N'Demo',GETDATE()),(N'İletişim',N'Demo',GETDATE());
 INSERT Giving.Volunteer(FirstName,LastName,Gender,VolunteerTeamId,CreatedBy,CreatedDateTime)
 SELECT N'Demo',N'Gönüllü '+CONVERT(nvarchar(10),Id),CASE WHEN Id%2=0 THEN 1 ELSE 0 END,Id,N'Demo',GETDATE() FROM Giving.VolunteerTeam;
END;
IF NOT EXISTS (SELECT 1 FROM Giving.Campaign)
 INSERT Giving.Campaign(Name,Description,Target,StartDate,EndDate,IsActive) VALUES
 (N'Kış Yardımları',N'Örnek gıda ve giysi desteği',30000,DATEADD(day,-30,CAST(GETDATE() AS date)),DATEADD(month,4,CAST(GETDATE() AS date)),1),
 (N'Eğitim Bursu Fonu',N'Örnek eğitim desteği',50000,DATEADD(day,-30,CAST(GETDATE() AS date)),DATEADD(month,4,CAST(GETDATE() AS date)),1),
 (N'Genel Destek Fonu',N'Kampanyadan bağımsız destek',10000,DATEADD(day,-30,CAST(GETDATE() AS date)),DATEADD(month,12,CAST(GETDATE() AS date)),1);
IF NOT EXISTS (SELECT 1 FROM Giving.Donor)
 INSERT Giving.Donor(Name,Email,Phone,IsActive) VALUES(N'Demo Bağışçı A',N'donor-a@example.invalid',NULL,1),(N'Demo Bağışçı B',N'donor-b@example.invalid',NULL,1);
IF NOT EXISTS (SELECT 1 FROM Giving.VolunteerProfile)
 INSERT Giving.VolunteerProfile(VolunteerId,Email,Skill,Status) SELECT Id,N'vol-'+CONVERT(nvarchar(10),Id)+N'@example.invalid',N'Saha desteği',3 FROM Giving.Volunteer;
IF NOT EXISTS(SELECT 1 FROM Giving.Donation)
BEGIN
 DECLARE @donor int=(SELECT MIN(Id) FROM Giving.Donor);
 INSERT Giving.Donation(DonorId,CampaignId,Kind,Amount,Quantity,PaymentMethod,Status,RecordedAt,RecordedBy)
 SELECT @donor,Id,0,CONVERT(decimal(18,2),Id*1250),0,N'Demo',1,GETDATE(),N'Demo' FROM Giving.Campaign;
 INSERT Giving.Receipt(DonationId,Number,IssuedAt)
 SELECT Id,N'DEMO-MKB-'+CONVERT(nvarchar(20),Id),GETDATE() FROM Giving.Donation;
END;
COMMIT;
GO
