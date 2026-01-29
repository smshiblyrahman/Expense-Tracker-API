-- =====================================================
-- Indexes for Performance Optimization
-- =====================================================

USE ExpenseTrackerDB;
GO

-- Users Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Users_Email' AND object_id = OBJECT_ID('dbo.Users'))
    CREATE NONCLUSTERED INDEX IX_Users_Email 
        ON [dbo].[Users] ([Email]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Users_RefreshToken' AND object_id = OBJECT_ID('dbo.Users'))
    CREATE NONCLUSTERED INDEX IX_Users_RefreshToken 
        ON [dbo].[Users] ([RefreshToken]) 
        WHERE [RefreshToken] IS NOT NULL;

-- Transactions Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Transactions_UserId_Date' AND object_id = OBJECT_ID('dbo.Transactions'))
    CREATE NONCLUSTERED INDEX IX_Transactions_UserId_Date 
        ON [dbo].[Transactions] ([UserId], [TransactionDate] DESC)
        INCLUDE ([Amount], [Type], [CategoryId]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Transactions_UserId_Category' AND object_id = OBJECT_ID('dbo.Transactions'))
    CREATE NONCLUSTERED INDEX IX_Transactions_UserId_Category 
        ON [dbo].[Transactions] ([UserId], [CategoryId], [TransactionDate])
        INCLUDE ([Amount], [Type]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Transactions_AccountId' AND object_id = OBJECT_ID('dbo.Transactions'))
    CREATE NONCLUSTERED INDEX IX_Transactions_AccountId 
        ON [dbo].[Transactions] ([AccountId], [TransactionDate])
        INCLUDE ([Amount], [Type]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Transactions_UserId_Type_Date' AND object_id = OBJECT_ID('dbo.Transactions'))
    CREATE NONCLUSTERED INDEX IX_Transactions_UserId_Type_Date 
        ON [dbo].[Transactions] ([UserId], [Type], [TransactionDate])
        INCLUDE ([Amount], [CategoryId]);

-- Categories Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Categories_UserId' AND object_id = OBJECT_ID('dbo.Categories'))
    CREATE NONCLUSTERED INDEX IX_Categories_UserId 
        ON [dbo].[Categories] ([UserId], [Type])
        WHERE [IsActive] = 1;

-- Accounts Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Accounts_UserId' AND object_id = OBJECT_ID('dbo.Accounts'))
    CREATE NONCLUSTERED INDEX IX_Accounts_UserId 
        ON [dbo].[Accounts] ([UserId])
        WHERE [IsActive] = 1;

-- Budgets Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Budgets_UserId_Dates' AND object_id = OBJECT_ID('dbo.Budgets'))
    CREATE NONCLUSTERED INDEX IX_Budgets_UserId_Dates 
        ON [dbo].[Budgets] ([UserId], [StartDate], [EndDate])
        WHERE [IsActive] = 1;

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Budgets_CategoryId' AND object_id = OBJECT_ID('dbo.Budgets'))
    CREATE NONCLUSTERED INDEX IX_Budgets_CategoryId 
        ON [dbo].[Budgets] ([CategoryId], [UserId])
        WHERE [IsActive] = 1;

-- Recurring Transactions Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_RecurringTransactions_NextOccurrence' AND object_id = OBJECT_ID('dbo.RecurringTransactions'))
    CREATE NONCLUSTERED INDEX IX_RecurringTransactions_NextOccurrence 
        ON [dbo].[RecurringTransactions] ([NextOccurrence], [UserId])
        WHERE [IsActive] = 1;

-- Notifications Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Notifications_UserId_Unread' AND object_id = OBJECT_ID('dbo.Notifications'))
    CREATE NONCLUSTERED INDEX IX_Notifications_UserId_Unread 
        ON [dbo].[Notifications] ([UserId], [IsRead])
        WHERE [IsRead] = 0;

-- Audit Logs Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AuditLogs_UserId_Date' AND object_id = OBJECT_ID('dbo.AuditLogs'))
    CREATE NONCLUSTERED INDEX IX_AuditLogs_UserId_Date 
        ON [dbo].[AuditLogs] ([UserId], [CreatedAt] DESC);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AuditLogs_Entity' AND object_id = OBJECT_ID('dbo.AuditLogs'))
    CREATE NONCLUSTERED INDEX IX_AuditLogs_Entity 
        ON [dbo].[AuditLogs] ([EntityType], [EntityId]);

PRINT 'All indexes created successfully!';
GO
