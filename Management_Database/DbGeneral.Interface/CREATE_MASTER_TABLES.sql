-- ============================================
-- Script untuk membuat tabel MasterTables
-- Tabel ini digunakan untuk menyimpan metadata tabel master
-- Jalankan di SQL Server Management Studio
-- ============================================

USE [Velasto]
GO

-- Buat tabel MasterTables untuk menyimpan metadata tabel master
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'MasterTables')
BEGIN
    CREATE TABLE [dbo].[MasterTables](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [TableName] [nvarchar](100) NOT NULL,
        [SchemaName] [nvarchar](50) NOT NULL,
        [Description] [nvarchar](500) NULL,
        [IsActive] [bit] NOT NULL DEFAULT(1),
        [CreatedDate] [datetime] NOT NULL DEFAULT(GETDATE()),
        [UpdatedDate] [datetime] NULL,
        CONSTRAINT [PK_MasterTables] PRIMARY KEY CLUSTERED ([Id] ASC)
    )
    
    PRINT 'Tabel MasterTables berhasil dibuat.'
END
ELSE
BEGIN
    PRINT 'Tabel MasterTables sudah ada.'
END
GO

-- Berikan permission ke user usrvelasto
GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[MasterTables] TO [usrvelasto]
GO

PRINT 'Permission berhasil diberikan.'
GO

