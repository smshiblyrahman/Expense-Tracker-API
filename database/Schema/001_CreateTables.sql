-- =====================================================
-- Expense Tracker Database Schema
-- Version: 1.0
-- Author: ExpenseTracker Team
-- =====================================================

USE master;
GO

-- Create Database
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'ExpenseTrackerDB')
BEGIN
    CREATE DATABASE ExpenseTrackerDB;
END
GO

USE ExpenseTrackerDB;
GO

-- =====================================================
-- Users Table
-- =====================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Users]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Users] (
        [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        [Email] NVARCHAR(255) NOT NULL UNIQUE,
        [PasswordHash] NVARCHAR(500) NOT NULL,
        [FirstName] NVARCHAR(100) NOT NULL,
        [LastName] NVARCHAR(100) NOT NULL,
        [PhoneNumber] NVARCHAR(20) NULL,
        [Currency] CHAR(3) DEFAULT 'USD',
        [TimeZone] NVARCHAR(50) DEFAULT 'UTC',
        [IsEmailVerified] BIT DEFAULT 0,
        [EmailVerificationToken] NVARCHAR(500) NULL,
        [PasswordResetToken] NVARCHAR(500) NULL,
        [PasswordResetExpiry] DATETIME2 NULL,
        [RefreshToken] NVARCHAR(500) NULL,
        [RefreshTokenExpiry] DATETIME2 NULL,
        [LastLoginAt] DATETIME2 NULL,
        [FailedLoginAttempts] INT DEFAULT 0,
        [LockoutEnd] DATETIME2 NULL,
        [TwoFactorEnabled] BIT DEFAULT 0,
        [TwoFactorSecret] NVARCHAR(100) NULL,
        [IsActive] BIT DEFAULT 1,
        [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE()
    );
END
GO

-- =====================================================
-- Categories Table
-- =====================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Categories]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Categories] (
        [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        [UserId] UNIQUEIDENTIFIER NULL, -- NULL for system categories
        [Name] NVARCHAR(100) NOT NULL,
        [Description] NVARCHAR(500) NULL,
        [Icon] NVARCHAR(50) NULL,
        [Color] CHAR(7) NULL, -- Hex color code
        [Type] TINYINT NOT NULL, -- 1: Income, 2: Expense, 3: Both
        [ParentCategoryId] UNIQUEIDENTIFIER NULL,
        [IsSystem] BIT DEFAULT 0,
        [IsActive] BIT DEFAULT 1,
        [SortOrder] INT DEFAULT 0,
        [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        CONSTRAINT FK_Categories_Users FOREIGN KEY ([UserId]) 
            REFERENCES [dbo].[Users]([Id]) ON DELETE SET NULL,
        CONSTRAINT FK_Categories_Parent FOREIGN KEY ([ParentCategoryId]) 
            REFERENCES [dbo].[Categories]([Id])
    );
END
GO

-- =====================================================
-- Accounts Table (Bank accounts, Wallets, etc.)
-- =====================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Accounts]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Accounts] (
        [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        [UserId] UNIQUEIDENTIFIER NOT NULL,
        [Name] NVARCHAR(100) NOT NULL,
        [Type] TINYINT NOT NULL, -- 1: Cash, 2: Bank, 3: Credit Card, 4: Investment, 5: Loan
        [Currency] CHAR(3) DEFAULT 'USD',
        [InitialBalance] DECIMAL(18,2) DEFAULT 0,
        [CurrentBalance] DECIMAL(18,2) DEFAULT 0,
        [CreditLimit] DECIMAL(18,2) NULL, -- For credit cards
        [Icon] NVARCHAR(50) NULL,
        [Color] CHAR(7) NULL,
        [IsIncludedInTotal] BIT DEFAULT 1,
        [IsActive] BIT DEFAULT 1,
        [SortOrder] INT DEFAULT 0,
        [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        CONSTRAINT FK_Accounts_Users FOREIGN KEY ([UserId]) 
            REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE
    );
END
GO

-- =====================================================
-- Transactions Table
-- =====================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Transactions]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Transactions] (
        [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        [UserId] UNIQUEIDENTIFIER NOT NULL,
        [AccountId] UNIQUEIDENTIFIER NOT NULL,
        [CategoryId] UNIQUEIDENTIFIER NOT NULL,
        [Type] TINYINT NOT NULL, -- 1: Income, 2: Expense, 3: Transfer
        [Amount] DECIMAL(18,2) NOT NULL,
        [Currency] CHAR(3) DEFAULT 'USD',
        [ExchangeRate] DECIMAL(18,6) DEFAULT 1,
        [Description] NVARCHAR(500) NULL,
        [Notes] NVARCHAR(2000) NULL,
        [TransactionDate] DATE NOT NULL,
        [TransactionTime] TIME NULL,
        [Payee] NVARCHAR(200) NULL,
        [Location] NVARCHAR(500) NULL,
        [Latitude] DECIMAL(10,8) NULL,
        [Longitude] DECIMAL(11,8) NULL,
        [Tags] NVARCHAR(500) NULL, -- Comma-separated tags
        [AttachmentUrl] NVARCHAR(1000) NULL,
        [IsRecurring] BIT DEFAULT 0,
        [RecurringTransactionId] UNIQUEIDENTIFIER NULL,
        [TransferToAccountId] UNIQUEIDENTIFIER NULL, -- For transfers
        [TransferTransactionId] UNIQUEIDENTIFIER NULL, -- Link to paired transfer
        [IsVoid] BIT DEFAULT 0,
        [VoidReason] NVARCHAR(500) NULL,
        [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        CONSTRAINT FK_Transactions_Users FOREIGN KEY ([UserId]) 
            REFERENCES [dbo].[Users]([Id]),
        CONSTRAINT FK_Transactions_Accounts FOREIGN KEY ([AccountId]) 
            REFERENCES [dbo].[Accounts]([Id]),
        CONSTRAINT FK_Transactions_Categories FOREIGN KEY ([CategoryId]) 
            REFERENCES [dbo].[Categories]([Id]),
        CONSTRAINT FK_Transactions_TransferAccount FOREIGN KEY ([TransferToAccountId]) 
            REFERENCES [dbo].[Accounts]([Id]),
        CONSTRAINT CK_Transactions_Amount CHECK ([Amount] > 0)
    );
END
GO

-- =====================================================
-- Budgets Table
-- =====================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Budgets]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Budgets] (
        [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        [UserId] UNIQUEIDENTIFIER NOT NULL,
        [CategoryId] UNIQUEIDENTIFIER NULL, -- NULL for overall budget
        [Name] NVARCHAR(100) NOT NULL,
        [Amount] DECIMAL(18,2) NOT NULL,
        [SpentAmount] DECIMAL(18,2) DEFAULT 0,
        [Period] TINYINT NOT NULL, -- 1: Daily, 2: Weekly, 3: Monthly, 4: Quarterly, 5: Yearly, 6: Custom
        [StartDate] DATE NOT NULL,
        [EndDate] DATE NOT NULL,
        [AlertThreshold] DECIMAL(5,2) DEFAULT 80.00, -- Percentage
        [AlertEnabled] BIT DEFAULT 1,
        [RolloverEnabled] BIT DEFAULT 0,
        [RolloverAmount] DECIMAL(18,2) DEFAULT 0,
        [Color] CHAR(7) NULL,
        [Notes] NVARCHAR(500) NULL,
        [IsActive] BIT DEFAULT 1,
        [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        CONSTRAINT FK_Budgets_Users FOREIGN KEY ([UserId]) 
            REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE,
        CONSTRAINT FK_Budgets_Categories FOREIGN KEY ([CategoryId]) 
            REFERENCES [dbo].[Categories]([Id]),
        CONSTRAINT CK_Budgets_Amount CHECK ([Amount] > 0),
        CONSTRAINT CK_Budgets_Dates CHECK ([EndDate] >= [StartDate]),
        CONSTRAINT CK_Budgets_Threshold CHECK ([AlertThreshold] BETWEEN 0 AND 100)
    );
END
GO

-- =====================================================
-- Recurring Transactions Table
-- =====================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RecurringTransactions]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[RecurringTransactions] (
        [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        [UserId] UNIQUEIDENTIFIER NOT NULL,
        [AccountId] UNIQUEIDENTIFIER NOT NULL,
        [CategoryId] UNIQUEIDENTIFIER NOT NULL,
        [Type] TINYINT NOT NULL, -- 1: Income, 2: Expense
        [Amount] DECIMAL(18,2) NOT NULL,
        [Description] NVARCHAR(500) NULL,
        [Payee] NVARCHAR(200) NULL,
        [RecurrenceType] TINYINT NOT NULL, -- 1: Daily, 2: Weekly, 3: Biweekly, 4: Monthly, 5: Quarterly, 6: Yearly
        [RecurrenceInterval] INT DEFAULT 1, -- Every X days/weeks/months
        [DayOfWeek] TINYINT NULL, -- 0-6 for weekly
        [DayOfMonth] TINYINT NULL, -- 1-31 for monthly
        [MonthOfYear] TINYINT NULL, -- 1-12 for yearly
        [StartDate] DATE NOT NULL,
        [EndDate] DATE NULL,
        [LastProcessedDate] DATE NULL,
        [NextOccurrence] DATE NOT NULL,
        [TotalOccurrences] INT NULL,
        [ProcessedOccurrences] INT DEFAULT 0,
        [AutoPost] BIT DEFAULT 0, -- Auto-create transaction or notify
        [IsActive] BIT DEFAULT 1,
        [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        CONSTRAINT FK_RecurringTransactions_Users FOREIGN KEY ([UserId]) 
            REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE,
        CONSTRAINT FK_RecurringTransactions_Accounts FOREIGN KEY ([AccountId]) 
            REFERENCES [dbo].[Accounts]([Id]),
        CONSTRAINT FK_RecurringTransactions_Categories FOREIGN KEY ([CategoryId]) 
            REFERENCES [dbo].[Categories]([Id])
    );
END
GO

-- =====================================================
-- Goals Table (Savings Goals)
-- =====================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Goals]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Goals] (
        [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        [UserId] UNIQUEIDENTIFIER NOT NULL,
        [AccountId] UNIQUEIDENTIFIER NULL, -- Link to savings account
        [Name] NVARCHAR(100) NOT NULL,
        [Description] NVARCHAR(500) NULL,
        [TargetAmount] DECIMAL(18,2) NOT NULL,
        [CurrentAmount] DECIMAL(18,2) DEFAULT 0,
        [TargetDate] DATE NULL,
        [Icon] NVARCHAR(50) NULL,
        [Color] CHAR(7) NULL,
        [Priority] TINYINT DEFAULT 3, -- 1: High, 2: Medium, 3: Low
        [IsCompleted] BIT DEFAULT 0,
        [CompletedAt] DATETIME2 NULL,
        [IsActive] BIT DEFAULT 1,
        [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        [UpdatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        CONSTRAINT FK_Goals_Users FOREIGN KEY ([UserId]) 
            REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE,
        CONSTRAINT FK_Goals_Accounts FOREIGN KEY ([AccountId]) 
            REFERENCES [dbo].[Accounts]([Id])
    );
END
GO

-- =====================================================
-- Notifications Table
-- =====================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Notifications]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Notifications] (
        [Id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
        [UserId] UNIQUEIDENTIFIER NOT NULL,
        [Type] TINYINT NOT NULL, -- 1: BudgetAlert, 2: RecurringReminder, 3: GoalProgress, 4: System
        [Title] NVARCHAR(200) NOT NULL,
        [Message] NVARCHAR(1000) NOT NULL,
        [RelatedEntityType] NVARCHAR(50) NULL,
        [RelatedEntityId] UNIQUEIDENTIFIER NULL,
        [IsRead] BIT DEFAULT 0,
        [ReadAt] DATETIME2 NULL,
        [IsSent] BIT DEFAULT 0,
        [SentAt] DATETIME2 NULL,
        [ExpiresAt] DATETIME2 NULL,
        [CreatedAt] DATETIME2 DEFAULT GETUTCDATE(),
        CONSTRAINT FK_Notifications_Users FOREIGN KEY ([UserId]) 
            REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE
    );
END
GO

-- =====================================================
-- Audit Log Table
-- =====================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[AuditLogs]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[AuditLogs] (
        [Id] BIGINT IDENTITY(1,1) PRIMARY KEY,
        [UserId] UNIQUEIDENTIFIER NULL,
        [EntityType] NVARCHAR(100) NOT NULL,
        [EntityId] NVARCHAR(100) NOT NULL,
        [Action] NVARCHAR(50) NOT NULL, -- CREATE, UPDATE, DELETE
        [OldValues] NVARCHAR(MAX) NULL,
        [NewValues] NVARCHAR(MAX) NULL,
        [IpAddress] NVARCHAR(45) NULL,
        [UserAgent] NVARCHAR(500) NULL,
        [CreatedAt] DATETIME2 DEFAULT GETUTCDATE()
    );
END
GO

PRINT 'All tables created successfully!';
GO
