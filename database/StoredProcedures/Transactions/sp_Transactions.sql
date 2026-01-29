USE ExpenseTrackerDB;
GO

-- =====================================================
-- sp_CreateTransaction
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_CreateTransaction]
    @UserId UNIQUEIDENTIFIER,
    @AccountId UNIQUEIDENTIFIER,
    @CategoryId UNIQUEIDENTIFIER,
    @Type TINYINT,
    @Amount DECIMAL(18,2),
    @Currency CHAR(3),
    @Description NVARCHAR(500),
    @Notes NVARCHAR(2000),
    @TransactionDate DATE,
    @TransactionTime TIME,
    @Payee NVARCHAR(200),
    @Location NVARCHAR(500),
    @Tags NVARCHAR(500),
    @TransferToAccountId UNIQUEIDENTIFIER = NULL,
    @TransactionId UNIQUEIDENTIFIER OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Validate account ownership
        IF NOT EXISTS (SELECT 1 FROM [dbo].[Accounts] WHERE [Id] = @AccountId AND [UserId] = @UserId AND [IsActive] = 1)
        BEGIN
            RAISERROR('Invalid account specified.', 16, 1);
            RETURN;
        END

        -- Generate new transaction ID
        SET @TransactionId = NEWID();

        -- Insert transaction
        INSERT INTO [dbo].[Transactions] (
            [Id], [UserId], [AccountId], [CategoryId], [Type], [Amount],
            [Currency], [Description], [Notes], [TransactionDate], [TransactionTime],
            [Payee], [Location], [Tags], [TransferToAccountId]
        )
        VALUES (
            @TransactionId, @UserId, @AccountId, @CategoryId, @Type, @Amount,
            @Currency, @Description, @Notes, @TransactionDate, @TransactionTime,
            @Payee, @Location, @Tags, @TransferToAccountId
        );

        -- Update account balance
        IF @Type = 1 -- Income
        BEGIN
            UPDATE [dbo].[Accounts]
            SET [CurrentBalance] = [CurrentBalance] + @Amount,
                [UpdatedAt] = GETUTCDATE()
            WHERE [Id] = @AccountId;
        END
        ELSE IF @Type = 2 -- Expense
        BEGIN
            UPDATE [dbo].[Accounts]
            SET [CurrentBalance] = [CurrentBalance] - @Amount,
                [UpdatedAt] = GETUTCDATE()
            WHERE [Id] = @AccountId;
        END
        ELSE IF @Type = 3 AND @TransferToAccountId IS NOT NULL -- Transfer
        BEGIN
            -- Decrease from source account
            UPDATE [dbo].[Accounts]
            SET [CurrentBalance] = [CurrentBalance] - @Amount,
                [UpdatedAt] = GETUTCDATE()
            WHERE [Id] = @AccountId;

            -- Increase in destination account
            UPDATE [dbo].[Accounts]
            SET [CurrentBalance] = [CurrentBalance] + @Amount,
                [UpdatedAt] = GETUTCDATE()
            WHERE [Id] = @TransferToAccountId;
        END

        -- Update budget spent amount if expense
        IF @Type = 2
        BEGIN
            UPDATE [dbo].[Budgets]
            SET [SpentAmount] = [SpentAmount] + @Amount,
                [UpdatedAt] = GETUTCDATE()
            WHERE [UserId] = @UserId
                AND ([CategoryId] = @CategoryId OR [CategoryId] IS NULL)
                AND [IsActive] = 1
                AND @TransactionDate BETWEEN [StartDate] AND [EndDate];
        END

        COMMIT TRANSACTION;

        -- Return the created transaction
        SELECT 
            t.*,
            c.[Name] AS CategoryName,
            c.[Icon] AS CategoryIcon,
            c.[Color] AS CategoryColor,
            a.[Name] AS AccountName
        FROM [dbo].[Transactions] t
        INNER JOIN [dbo].[Categories] c ON t.[CategoryId] = c.[Id]
        INNER JOIN [dbo].[Accounts] a ON t.[AccountId] = a.[Id]
        WHERE t.[Id] = @TransactionId;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        
        THROW;
    END CATCH
END
GO

-- =====================================================
-- sp_GetTransactionById
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_GetTransactionById]
    @TransactionId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        t.[Id],
        t.[UserId],
        t.[AccountId],
        t.[CategoryId],
        t.[Type],
        t.[Amount],
        t.[Currency],
        t.[Description],
        t.[Notes],
        t.[TransactionDate],
        t.[TransactionTime],
        t.[Payee],
        t.[Location],
        t.[Tags],
        t.[AttachmentUrl],
        t.[IsRecurring],
        t.[CreatedAt],
        t.[UpdatedAt],
        c.[Name] AS CategoryName,
        c.[Icon] AS CategoryIcon,
        c.[Color] AS CategoryColor,
        a.[Name] AS AccountName,
        a.[Type] AS AccountType
    FROM [dbo].[Transactions] t
    INNER JOIN [dbo].[Categories] c ON t.[CategoryId] = c.[Id]
    INNER JOIN [dbo].[Accounts] a ON t.[AccountId] = a.[Id]
    WHERE t.[Id] = @TransactionId 
        AND t.[UserId] = @UserId
        AND t.[IsVoid] = 0;
END
GO

-- =====================================================
-- sp_GetTransactions (with pagination and filtering)
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_GetTransactions]
    @UserId UNIQUEIDENTIFIER,
    @AccountId UNIQUEIDENTIFIER = NULL,
    @CategoryId UNIQUEIDENTIFIER = NULL,
    @Type TINYINT = NULL,
    @StartDate DATE = NULL,
    @EndDate DATE = NULL,
    @MinAmount DECIMAL(18,2) = NULL,
    @MaxAmount DECIMAL(18,2) = NULL,
    @SearchTerm NVARCHAR(100) = NULL,
    @Tags NVARCHAR(500) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 20,
    @SortBy NVARCHAR(50) = 'TransactionDate',
    @SortDirection NVARCHAR(4) = 'DESC'
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset INT = (@PageNumber - 1) * @PageSize;

    -- Get total count
    SELECT COUNT(*) AS TotalCount
    FROM [dbo].[Transactions] t
    WHERE t.[UserId] = @UserId
        AND t.[IsVoid] = 0
        AND (@AccountId IS NULL OR t.[AccountId] = @AccountId)
        AND (@CategoryId IS NULL OR t.[CategoryId] = @CategoryId)
        AND (@Type IS NULL OR t.[Type] = @Type)
        AND (@StartDate IS NULL OR t.[TransactionDate] >= @StartDate)
        AND (@EndDate IS NULL OR t.[TransactionDate] <= @EndDate)
        AND (@MinAmount IS NULL OR t.[Amount] >= @MinAmount)
        AND (@MaxAmount IS NULL OR t.[Amount] <= @MaxAmount)
        AND (@SearchTerm IS NULL OR 
            t.[Description] LIKE '%' + @SearchTerm + '%' OR
            t.[Payee] LIKE '%' + @SearchTerm + '%' OR
            t.[Notes] LIKE '%' + @SearchTerm + '%')
        AND (@Tags IS NULL OR t.[Tags] LIKE '%' + @Tags + '%');

    -- Get paginated results
    SELECT 
        t.[Id],
        t.[UserId],
        t.[AccountId],
        t.[CategoryId],
        t.[Type],
        t.[Amount],
        t.[Currency],
        t.[Description],
        t.[Notes],
        t.[TransactionDate],
        t.[TransactionTime],
        t.[Payee],
        t.[Location],
        t.[Tags],
        t.[AttachmentUrl],
        t.[IsRecurring],
        t.[CreatedAt],
        t.[UpdatedAt],
        c.[Name] AS CategoryName,
        c.[Icon] AS CategoryIcon,
        c.[Color] AS CategoryColor,
        a.[Name] AS AccountName,
        a.[Type] AS AccountType
    FROM [dbo].[Transactions] t
    INNER JOIN [dbo].[Categories] c ON t.[CategoryId] = c.[Id]
    INNER JOIN [dbo].[Accounts] a ON t.[AccountId] = a.[Id]
    WHERE t.[UserId] = @UserId
        AND t.[IsVoid] = 0
        AND (@AccountId IS NULL OR t.[AccountId] = @AccountId)
        AND (@CategoryId IS NULL OR t.[CategoryId] = @CategoryId)
        AND (@Type IS NULL OR t.[Type] = @Type)
        AND (@StartDate IS NULL OR t.[TransactionDate] >= @StartDate)
        AND (@EndDate IS NULL OR t.[TransactionDate] <= @EndDate)
        AND (@MinAmount IS NULL OR t.[Amount] >= @MinAmount)
        AND (@MaxAmount IS NULL OR t.[Amount] <= @MaxAmount)
        AND (@SearchTerm IS NULL OR 
            t.[Description] LIKE '%' + @SearchTerm + '%' OR
            t.[Payee] LIKE '%' + @SearchTerm + '%' OR
            t.[Notes] LIKE '%' + @SearchTerm + '%')
        AND (@Tags IS NULL OR t.[Tags] LIKE '%' + @Tags + '%')
    ORDER BY 
        CASE WHEN @SortBy = 'TransactionDate' AND @SortDirection = 'DESC' THEN t.[TransactionDate] END DESC,
        CASE WHEN @SortBy = 'TransactionDate' AND @SortDirection = 'ASC' THEN t.[TransactionDate] END ASC,
        CASE WHEN @SortBy = 'Amount' AND @SortDirection = 'DESC' THEN t.[Amount] END DESC,
        CASE WHEN @SortBy = 'Amount' AND @SortDirection = 'ASC' THEN t.[Amount] END ASC,
        CASE WHEN @SortBy = 'CreatedAt' AND @SortDirection = 'DESC' THEN t.[CreatedAt] END DESC,
        CASE WHEN @SortBy = 'CreatedAt' AND @SortDirection = 'ASC' THEN t.[CreatedAt] END ASC
    OFFSET @Offset ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- =====================================================
-- sp_GetTransactionSummary
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_GetTransactionSummary]
    @UserId UNIQUEIDENTIFIER,
    @StartDate DATE,
    @EndDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) AS TotalIncome,
        ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS TotalExpenses,
        ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) - 
        ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS NetAmount,
        COUNT(*) AS TransactionCount
    FROM [dbo].[Transactions]
    WHERE [UserId] = @UserId
        AND [IsVoid] = 0
        AND [TransactionDate] BETWEEN @StartDate AND @EndDate;
END
GO

-- =====================================================
-- sp_UpdateTransaction
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_UpdateTransaction]
    @TransactionId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @AccountId UNIQUEIDENTIFIER,
    @CategoryId UNIQUEIDENTIFIER,
    @Type TINYINT,
    @Amount DECIMAL(18,2),
    @Description NVARCHAR(500),
    @Notes NVARCHAR(2000),
    @TransactionDate DATE,
    @TransactionTime TIME,
    @Payee NVARCHAR(200),
    @Location NVARCHAR(500),
    @Tags NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Get old transaction details
        DECLARE @OldAccountId UNIQUEIDENTIFIER;
        DECLARE @OldAmount DECIMAL(18,2);
        DECLARE @OldType TINYINT;
        DECLARE @OldCategoryId UNIQUEIDENTIFIER;
        DECLARE @OldTransactionDate DATE;

        SELECT 
            @OldAccountId = [AccountId],
            @OldAmount = [Amount],
            @OldType = [Type],
            @OldCategoryId = [CategoryId],
            @OldTransactionDate = [TransactionDate]
        FROM [dbo].[Transactions]
        WHERE [Id] = @TransactionId AND [UserId] = @UserId;

        IF @OldAccountId IS NULL
        BEGIN
            RAISERROR('Transaction not found.', 16, 1);
            RETURN;
        END

        -- Reverse old balance changes
        IF @OldType = 1 -- Was Income
            UPDATE [dbo].[Accounts] SET [CurrentBalance] = [CurrentBalance] - @OldAmount WHERE [Id] = @OldAccountId;
        ELSE IF @OldType = 2 -- Was Expense
            UPDATE [dbo].[Accounts] SET [CurrentBalance] = [CurrentBalance] + @OldAmount WHERE [Id] = @OldAccountId;

        -- Apply new balance changes
        IF @Type = 1 -- Income
            UPDATE [dbo].[Accounts] SET [CurrentBalance] = [CurrentBalance] + @Amount WHERE [Id] = @AccountId;
        ELSE IF @Type = 2 -- Expense
            UPDATE [dbo].[Accounts] SET [CurrentBalance] = [CurrentBalance] - @Amount WHERE [Id] = @AccountId;

        -- Update transaction
        UPDATE [dbo].[Transactions]
        SET 
            [AccountId] = @AccountId,
            [CategoryId] = @CategoryId,
            [Type] = @Type,
            [Amount] = @Amount,
            [Description] = @Description,
            [Notes] = @Notes,
            [TransactionDate] = @TransactionDate,
            [TransactionTime] = @TransactionTime,
            [Payee] = @Payee,
            [Location] = @Location,
            [Tags] = @Tags,
            [UpdatedAt] = GETUTCDATE()
        WHERE [Id] = @TransactionId;

        -- Update budget spent amounts
        IF @OldType = 2
        BEGIN
            UPDATE [dbo].[Budgets]
            SET [SpentAmount] = [SpentAmount] - @OldAmount
            WHERE [UserId] = @UserId
                AND ([CategoryId] = @OldCategoryId OR [CategoryId] IS NULL)
                AND [IsActive] = 1
                AND @OldTransactionDate BETWEEN [StartDate] AND [EndDate];
        END

        IF @Type = 2
        BEGIN
            UPDATE [dbo].[Budgets]
            SET [SpentAmount] = [SpentAmount] + @Amount
            WHERE [UserId] = @UserId
                AND ([CategoryId] = @CategoryId OR [CategoryId] IS NULL)
                AND [IsActive] = 1
                AND @TransactionDate BETWEEN [StartDate] AND [EndDate];
        END

        COMMIT TRANSACTION;

        -- Return updated transaction
        SELECT t.*, c.[Name] AS CategoryName, a.[Name] AS AccountName
        FROM [dbo].[Transactions] t
        INNER JOIN [dbo].[Categories] c ON t.[CategoryId] = c.[Id]
        INNER JOIN [dbo].[Accounts] a ON t.[AccountId] = a.[Id]
        WHERE t.[Id] = @TransactionId;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- =====================================================
-- sp_DeleteTransaction (Soft delete / Void)
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_DeleteTransaction]
    @TransactionId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @VoidReason NVARCHAR(500) = NULL,
    @HardDelete BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @AccountId UNIQUEIDENTIFIER;
        DECLARE @Amount DECIMAL(18,2);
        DECLARE @Type TINYINT;
        DECLARE @CategoryId UNIQUEIDENTIFIER;
        DECLARE @TransactionDate DATE;

        SELECT 
            @AccountId = [AccountId],
            @Amount = [Amount],
            @Type = [Type],
            @CategoryId = [CategoryId],
            @TransactionDate = [TransactionDate]
        FROM [dbo].[Transactions]
        WHERE [Id] = @TransactionId AND [UserId] = @UserId AND [IsVoid] = 0;

        IF @AccountId IS NULL
        BEGIN
            RAISERROR('Transaction not found or already voided.', 16, 1);
            RETURN;
        END

        -- Reverse balance changes
        IF @Type = 1
            UPDATE [dbo].[Accounts] SET [CurrentBalance] = [CurrentBalance] - @Amount WHERE [Id] = @AccountId;
        ELSE IF @Type = 2
            UPDATE [dbo].[Accounts] SET [CurrentBalance] = [CurrentBalance] + @Amount WHERE [Id] = @AccountId;

        -- Update budget if expense
        IF @Type = 2
        BEGIN
            UPDATE [dbo].[Budgets]
            SET [SpentAmount] = [SpentAmount] - @Amount
            WHERE [UserId] = @UserId
                AND ([CategoryId] = @CategoryId OR [CategoryId] IS NULL)
                AND [IsActive] = 1
                AND @TransactionDate BETWEEN [StartDate] AND [EndDate];
        END

        IF @HardDelete = 1
        BEGIN
            DELETE FROM [dbo].[Transactions] WHERE [Id] = @TransactionId;
        END
        ELSE
        BEGIN
            UPDATE [dbo].[Transactions]
            SET [IsVoid] = 1,
                [VoidReason] = @VoidReason,
                [UpdatedAt] = GETUTCDATE()
            WHERE [Id] = @TransactionId;
        END

        COMMIT TRANSACTION;

        SELECT 'Transaction deleted successfully' AS Message;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

PRINT 'Transaction stored procedures created successfully!';
GO
