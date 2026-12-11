-- ĐÃ THỰC THI ngày 2026-12-09 sau khi người dùng cho phép rõ ràng.
-- Kết quả: 9 User bị vô hiệu hóa, 4 refresh token thu hồi, 0 reset token; không xóa bản ghi.
-- Bằng chứng: docs/Phase4RemediationVerification.txt. Không tự chạy lại.
-- Không xóa dữ liệu; chỉ vô hiệu hóa 9 account giả và thu hồi token liên quan.
USE [BookingCareDB];
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF (SELECT COUNT(*) FROM dbo.Users
    WHERE Id IN (1,2,3,4,5,6,7,9,10)
      AND Email LIKE N'%@example.invalid'
      AND FullName IN (N'Synthetic',N'Synthetic Auth',N'Race registration')) <> 9
BEGIN
    ROLLBACK TRANSACTION;
    THROW 51000, 'Incident rows changed. Review manually before applying.', 1;
END;
DECLARE @UtcNow datetime2 = SYSUTCDATETIME();
UPDATE dbo.Users SET IsActive=0, UpdatedAt=@UtcNow WHERE Id IN (1,2,3,4,5,6,7,9,10);
UPDATE dbo.RefreshTokens SET RevokedAt=@UtcNow
WHERE UserId IN (1,2,3,4,5,6,7,9,10) AND RevokedAt IS NULL;
UPDATE dbo.PasswordResetTokens SET RevokedAt=@UtcNow
WHERE UserId IN (1,2,3,4,5,6,7,9,10) AND RevokedAt IS NULL AND UsedAt IS NULL;
COMMIT TRANSACTION;
