BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212075154_AddOrderPaymentStatus'
)
BEGIN
    ALTER TABLE [DonHangs] ADD [ngayThanhToan] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212075154_AddOrderPaymentStatus'
)
BEGIN
    ALTER TABLE [DonHangs] ADD [trangThaiThanhToan] nvarchar(20) NOT NULL DEFAULT N'ChuaThanhToan';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212075154_AddOrderPaymentStatus'
)
BEGIN
    EXEC(N'ALTER TABLE [DonHangs] ADD CONSTRAINT [CK_DonHang_trangThaiThanhToan] CHECK ([trangThaiThanhToan] IN (N''ChuaThanhToan'', N''ChoXacNhan'', N''DaThanhToan''))');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212075154_AddOrderPaymentStatus'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212075154_AddOrderPaymentStatus', N'8.0.1');
END;
GO

COMMIT;
GO

