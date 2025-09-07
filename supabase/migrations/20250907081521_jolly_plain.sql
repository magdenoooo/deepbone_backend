-- =============================================
-- DeepBone Medical X-Ray Analysis Database Schema
-- Database: deepbone_db
-- SQL Server Compatible Script
-- =============================================

USE master;
GO

-- Create database if it doesn't exist
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'deepbone_db')
BEGIN
    CREATE DATABASE deepbone_db;
END
GO

USE deepbone_db;
GO

-- =============================================
-- Drop existing tables in correct order (reverse dependency order)
-- =============================================

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[SupportTickets]') AND type in (N'U'))
    DROP TABLE [dbo].[SupportTickets];
GO

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Notifications]') AND type in (N'U'))
    DROP TABLE [dbo].[Notifications];
GO

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[AnalysisResults]') AND type in (N'U'))
    DROP TABLE [dbo].[AnalysisResults];
GO

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PatientInfo]') AND type in (N'U'))
    DROP TABLE [dbo].[PatientInfo];
GO

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Cases]') AND type in (N'U'))
    DROP TABLE [dbo].[Cases];
GO

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Doctors]') AND type in (N'U'))
    DROP TABLE [dbo].[Doctors];
GO

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Users]') AND type in (N'U'))
    DROP TABLE [dbo].[Users];
GO

-- =============================================
-- Create Tables
-- =============================================

-- Users Table
CREATE TABLE [dbo].[Users] (
    [Id] UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    [Email] NVARCHAR(256) NOT NULL,
    [PasswordHash] NVARCHAR(MAX) NOT NULL,
    [FirstName] NVARCHAR(100) NOT NULL,
    [LastName] NVARCHAR(100) NOT NULL,
    [Role] NVARCHAR(20) NOT NULL DEFAULT 'User',
    [IsVerified] BIT NOT NULL DEFAULT 0,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 NULL,
    
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Users_Email] UNIQUE ([Email]),
    CONSTRAINT [CK_Users_Role] CHECK ([Role] IN ('Admin', 'Doctor', 'User')),
    CONSTRAINT [CK_Users_Email_Format] CHECK ([Email] LIKE '%@%.%')
);
GO

-- Doctors Table
CREATE TABLE [dbo].[Doctors] (
    [Id] UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [LicenseNumber] NVARCHAR(50) NOT NULL,
    [LicenseUrl] NVARCHAR(MAX) NULL,
    [Specialization] NVARCHAR(100) NOT NULL,
    [Hospital] NVARCHAR(100) NOT NULL,
    [Department] NVARCHAR(100) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 NULL,
    
    CONSTRAINT [PK_Doctors] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Doctors_UserId] UNIQUE ([UserId]),
    CONSTRAINT [UQ_Doctors_LicenseNumber] UNIQUE ([LicenseNumber]),
    CONSTRAINT [FK_Doctors_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE
);
GO

-- Cases Table
CREATE TABLE [dbo].[Cases] (
    [Id] UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    [CaseNumber] NVARCHAR(50) NOT NULL,
    [Title] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(MAX) NULL,
    [ImageUrl] NVARCHAR(MAX) NOT NULL,
    [ReportUrl] NVARCHAR(MAX) NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [Priority] INT NOT NULL DEFAULT 1,
    [DoctorId] UNIQUEIDENTIFIER NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 NULL,
    
    CONSTRAINT [PK_Cases] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Cases_CaseNumber] UNIQUE ([CaseNumber]),
    CONSTRAINT [CK_Cases_Status] CHECK ([Status] IN ('Pending', 'Processing', 'Completed', 'Failed')),
    CONSTRAINT [CK_Cases_Priority] CHECK ([Priority] BETWEEN 1 AND 5),
    CONSTRAINT [FK_Cases_Doctors] FOREIGN KEY ([DoctorId]) REFERENCES [dbo].[Doctors]([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_Cases_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE
);
GO

-- PatientInfo Table
CREATE TABLE [dbo].[PatientInfo] (
    [Id] UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    [CaseId] UNIQUEIDENTIFIER NOT NULL,
    [AgeGroup] NVARCHAR(50) NULL,
    [Gender] NVARCHAR(10) NULL,
    [AthleticActivity] NVARCHAR(100) NULL,
    [Symptoms] NVARCHAR(MAX) NULL,
    [InjuryLocation] NVARCHAR(100) NULL,
    [PainSeverity] INT NULL,
    [History] NVARCHAR(MAX) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 NULL,
    
    CONSTRAINT [PK_PatientInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_PatientInfo_CaseId] UNIQUE ([CaseId]),
    CONSTRAINT [CK_PatientInfo_Gender] CHECK ([Gender] IN ('Male', 'Female', 'Other') OR [Gender] IS NULL),
    CONSTRAINT [CK_PatientInfo_PainSeverity] CHECK ([PainSeverity] BETWEEN 0 AND 10 OR [PainSeverity] IS NULL),
    CONSTRAINT [FK_PatientInfo_Cases] FOREIGN KEY ([CaseId]) REFERENCES [dbo].[Cases]([Id]) ON DELETE CASCADE
);
GO

-- AnalysisResults Table
CREATE TABLE [dbo].[AnalysisResults] (
    [Id] UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    [CaseId] UNIQUEIDENTIFIER NOT NULL,
    [Diagnosis] NVARCHAR(MAX) NOT NULL,
    [ConfidenceScore] FLOAT NOT NULL,
    [Recommendations] NVARCHAR(MAX) NULL,
    [UrgencyLevel] NVARCHAR(20) NOT NULL DEFAULT 'Medium',
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 NULL,
    
    CONSTRAINT [PK_AnalysisResults] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_AnalysisResults_CaseId] UNIQUE ([CaseId]),
    CONSTRAINT [CK_AnalysisResults_UrgencyLevel] CHECK ([UrgencyLevel] IN ('Low', 'Medium', 'High')),
    CONSTRAINT [CK_AnalysisResults_ConfidenceScore] CHECK ([ConfidenceScore] BETWEEN 0.0 AND 1.0),
    CONSTRAINT [FK_AnalysisResults_Cases] FOREIGN KEY ([CaseId]) REFERENCES [dbo].[Cases]([Id]) ON DELETE CASCADE
);
GO

-- Notifications Table
CREATE TABLE [dbo].[Notifications] (
    [Id] UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [Title] NVARCHAR(200) NOT NULL,
    [Message] NVARCHAR(MAX) NOT NULL,
    [Type] NVARCHAR(50) NOT NULL DEFAULT 'Info',
    [IsRead] BIT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    
    CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Notifications_Type] CHECK ([Type] IN ('Info', 'Warning', 'Error', 'Success')),
    CONSTRAINT [FK_Notifications_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE
);
GO

-- SupportTickets Table
CREATE TABLE [dbo].[SupportTickets] (
    [Id] UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    [TicketNumber] NVARCHAR(50) NOT NULL,
    [Subject] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(MAX) NOT NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Open',
    [AssigneeId] UNIQUEIDENTIFIER NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 NULL,
    
    CONSTRAINT [PK_SupportTickets] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_SupportTickets_TicketNumber] UNIQUE ([TicketNumber]),
    CONSTRAINT [CK_SupportTickets_Status] CHECK ([Status] IN ('Open', 'InProgress', 'Closed')),
    CONSTRAINT [FK_SupportTickets_Assignee] FOREIGN KEY ([AssigneeId]) REFERENCES [dbo].[Users]([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_SupportTickets_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE
);
GO

-- =============================================
-- Create Indexes for Performance
-- =============================================

-- Users table indexes
CREATE NONCLUSTERED INDEX [IX_Users_Email] ON [dbo].[Users] ([Email]);
CREATE NONCLUSTERED INDEX [IX_Users_Role] ON [dbo].[Users] ([Role]);
CREATE NONCLUSTERED INDEX [IX_Users_IsActive] ON [dbo].[Users] ([IsActive]);
CREATE NONCLUSTERED INDEX [IX_Users_CreatedAt] ON [dbo].[Users] ([CreatedAt]);
GO

-- Doctors table indexes
CREATE NONCLUSTERED INDEX [IX_Doctors_UserId] ON [dbo].[Doctors] ([UserId]);
CREATE NONCLUSTERED INDEX [IX_Doctors_LicenseNumber] ON [dbo].[Doctors] ([LicenseNumber]);
CREATE NONCLUSTERED INDEX [IX_Doctors_Specialization] ON [dbo].[Doctors] ([Specialization]);
GO

-- Cases table indexes
CREATE NONCLUSTERED INDEX [IX_Cases_CaseNumber] ON [dbo].[Cases] ([CaseNumber]);
CREATE NONCLUSTERED INDEX [IX_Cases_Status] ON [dbo].[Cases] ([Status]);
CREATE NONCLUSTERED INDEX [IX_Cases_Priority] ON [dbo].[Cases] ([Priority]);
CREATE NONCLUSTERED INDEX [IX_Cases_DoctorId] ON [dbo].[Cases] ([DoctorId]);
CREATE NONCLUSTERED INDEX [IX_Cases_UserId] ON [dbo].[Cases] ([UserId]);
CREATE NONCLUSTERED INDEX [IX_Cases_CreatedAt] ON [dbo].[Cases] ([CreatedAt]);
CREATE NONCLUSTERED INDEX [IX_Cases_Status_Priority] ON [dbo].[Cases] ([Status], [Priority]);
GO

-- PatientInfo table indexes
CREATE NONCLUSTERED INDEX [IX_PatientInfo_CaseId] ON [dbo].[PatientInfo] ([CaseId]);
CREATE NONCLUSTERED INDEX [IX_PatientInfo_AgeGroup] ON [dbo].[PatientInfo] ([AgeGroup]);
CREATE NONCLUSTERED INDEX [IX_PatientInfo_Gender] ON [dbo].[PatientInfo] ([Gender]);
GO

-- AnalysisResults table indexes
CREATE NONCLUSTERED INDEX [IX_AnalysisResults_CaseId] ON [dbo].[AnalysisResults] ([CaseId]);
CREATE NONCLUSTERED INDEX [IX_AnalysisResults_UrgencyLevel] ON [dbo].[AnalysisResults] ([UrgencyLevel]);
CREATE NONCLUSTERED INDEX [IX_AnalysisResults_ConfidenceScore] ON [dbo].[AnalysisResults] ([ConfidenceScore]);
GO

-- Notifications table indexes
CREATE NONCLUSTERED INDEX [IX_Notifications_UserId] ON [dbo].[Notifications] ([UserId]);
CREATE NONCLUSTERED INDEX [IX_Notifications_IsRead] ON [dbo].[Notifications] ([IsRead]);
CREATE NONCLUSTERED INDEX [IX_Notifications_Type] ON [dbo].[Notifications] ([Type]);
CREATE NONCLUSTERED INDEX [IX_Notifications_CreatedAt] ON [dbo].[Notifications] ([CreatedAt]);
CREATE NONCLUSTERED INDEX [IX_Notifications_UserId_IsRead] ON [dbo].[Notifications] ([UserId], [IsRead]);
GO

-- SupportTickets table indexes
CREATE NONCLUSTERED INDEX [IX_SupportTickets_TicketNumber] ON [dbo].[SupportTickets] ([TicketNumber]);
CREATE NONCLUSTERED INDEX [IX_SupportTickets_Status] ON [dbo].[SupportTickets] ([Status]);
CREATE NONCLUSTERED INDEX [IX_SupportTickets_AssigneeId] ON [dbo].[SupportTickets] ([AssigneeId]);
CREATE NONCLUSTERED INDEX [IX_SupportTickets_UserId] ON [dbo].[SupportTickets] ([UserId]);
CREATE NONCLUSTERED INDEX [IX_SupportTickets_CreatedAt] ON [dbo].[SupportTickets] ([CreatedAt]);
GO

-- =============================================
-- Create Views for Common Queries
-- =============================================

-- View for Cases with Patient Info and Analysis Results
CREATE VIEW [dbo].[vw_CaseDetails] AS
SELECT 
    c.[Id] AS CaseId,
    c.[CaseNumber],
    c.[Title],
    c.[Description],
    c.[ImageUrl],
    c.[ReportUrl],
    c.[Status],
    c.[Priority],
    c.[CreatedAt] AS CaseCreatedAt,
    c.[UpdatedAt] AS CaseUpdatedAt,
    
    -- User Information
    u.[FirstName] + ' ' + u.[LastName] AS PatientName,
    u.[Email] AS PatientEmail,
    
    -- Doctor Information
    d.[Id] AS DoctorId,
    du.[FirstName] + ' ' + du.[LastName] AS DoctorName,
    d.[Specialization],
    d.[Hospital],
    
    -- Patient Info
    pi.[AgeGroup],
    pi.[Gender],
    pi.[AthleticActivity],
    pi.[Symptoms],
    pi.[InjuryLocation],
    pi.[PainSeverity],
    pi.[History],
    
    -- Analysis Results
    ar.[Diagnosis],
    ar.[ConfidenceScore],
    ar.[Recommendations],
    ar.[UrgencyLevel]
    
FROM [dbo].[Cases] c
INNER JOIN [dbo].[Users] u ON c.[UserId] = u.[Id]
LEFT JOIN [dbo].[Doctors] d ON c.[DoctorId] = d.[Id]
LEFT JOIN [dbo].[Users] du ON d.[UserId] = du.[Id]
LEFT JOIN [dbo].[PatientInfo] pi ON c.[Id] = pi.[CaseId]
LEFT JOIN [dbo].[AnalysisResults] ar ON c.[Id] = ar.[CaseId];
GO

-- View for User Dashboard Statistics
CREATE VIEW [dbo].[vw_UserDashboard] AS
SELECT 
    u.[Id] AS UserId,
    u.[FirstName] + ' ' + u.[LastName] AS FullName,
    u.[Email],
    u.[Role],
    
    -- Case Statistics
    COUNT(c.[Id]) AS TotalCases,
    SUM(CASE WHEN c.[Status] = 'Pending' THEN 1 ELSE 0 END) AS PendingCases,
    SUM(CASE WHEN c.[Status] = 'Processing' THEN 1 ELSE 0 END) AS ProcessingCases,
    SUM(CASE WHEN c.[Status] = 'Completed' THEN 1 ELSE 0 END) AS CompletedCases,
    SUM(CASE WHEN c.[Status] = 'Failed' THEN 1 ELSE 0 END) AS FailedCases,
    
    -- Notification Statistics
    (SELECT COUNT(*) FROM [dbo].[Notifications] n WHERE n.[UserId] = u.[Id] AND n.[IsRead] = 0) AS UnreadNotifications,
    
    -- Support Ticket Statistics
    (SELECT COUNT(*) FROM [dbo].[SupportTickets] st WHERE st.[UserId] = u.[Id] AND st.[Status] != 'Closed') AS OpenTickets
    
FROM [dbo].[Users] u
LEFT JOIN [dbo].[Cases] c ON u.[Id] = c.[UserId]
GROUP BY u.[Id], u.[FirstName], u.[LastName], u.[Email], u.[Role];
GO

-- =============================================
-- Insert Sample Data (Optional)
-- =============================================

-- Insert Admin User
INSERT INTO [dbo].[Users] ([Id], [Email], [PasswordHash], [FirstName], [LastName], [Role], [IsVerified], [IsActive])
VALUES 
    (NEWID(), 'admin@deepbone.com', '$2a$11$example.hash.for.admin.user', 'System', 'Administrator', 'Admin', 1, 1);
GO

-- =============================================
-- Create Stored Procedures for Common Operations
-- =============================================

-- Procedure to get case statistics
CREATE PROCEDURE [dbo].[sp_GetCaseStatistics]
    @UserId UNIQUEIDENTIFIER = NULL,
    @DoctorId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        COUNT(*) AS TotalCases,
        SUM(CASE WHEN [Status] = 'Pending' THEN 1 ELSE 0 END) AS PendingCases,
        SUM(CASE WHEN [Status] = 'Processing' THEN 1 ELSE 0 END) AS ProcessingCases,
        SUM(CASE WHEN [Status] = 'Completed' THEN 1 ELSE 0 END) AS CompletedCases,
        SUM(CASE WHEN [Status] = 'Failed' THEN 1 ELSE 0 END) AS FailedCases,
        AVG(CAST([Priority] AS FLOAT)) AS AveragePriority
    FROM [dbo].[Cases]
    WHERE (@UserId IS NULL OR [UserId] = @UserId)
      AND (@DoctorId IS NULL OR [DoctorId] = @DoctorId);
END
GO

-- Procedure to mark notifications as read
CREATE PROCEDURE [dbo].[sp_MarkNotificationsAsRead]
    @UserId UNIQUEIDENTIFIER,
    @NotificationIds NVARCHAR(MAX) = NULL -- Comma-separated list of notification IDs
AS
BEGIN
    SET NOCOUNT ON;
    
    IF @NotificationIds IS NULL
    BEGIN
        -- Mark all notifications as read for the user
        UPDATE [dbo].[Notifications]
        SET [IsRead] = 1
        WHERE [UserId] = @UserId AND [IsRead] = 0;
    END
    ELSE
    BEGIN
        -- Mark specific notifications as read
        UPDATE [dbo].[Notifications]
        SET [IsRead] = 1
        WHERE [UserId] = @UserId 
          AND [Id] IN (SELECT value FROM STRING_SPLIT(@NotificationIds, ','));
    END
END
GO

-- =============================================
-- Script Completion Message
-- =============================================

PRINT 'DeepBone database schema created successfully!';
PRINT 'Database: deepbone_db';
PRINT 'Tables created: Users, Doctors, Cases, PatientInfo, AnalysisResults, Notifications, SupportTickets';
PRINT 'Views created: vw_CaseDetails, vw_UserDashboard';
PRINT 'Stored procedures created: sp_GetCaseStatistics, sp_MarkNotificationsAsRead';
PRINT 'All indexes and constraints have been applied.';
GO