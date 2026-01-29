USE ExpenseTrackerDB;
GO

-- =====================================================
-- sp_CreateBudget
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_CreateBudget]
    @UserId UNIQUEIDENTIFIER,
    @CategoryId UNIQUEIDENTIFIER = NULL,
    @Name NVARCHAR(100),
    @Amount DECIMAL(18,2),
    @Period TINYINT,
    @StartDate DATE,
    @EndDate DATE,
    @AlertThreshold DECIMAL(5,2) = 80,
    @AlertEnabled BIT = 1,
    @RolloverEnabled BIT = 0,
    @Color CHAR(7) = NULL,
    @Notes NVARCHAR(500) = NULL,
    @BudgetId UNIQUEIDENTIFIER OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Check for overlapping budgets
    IF EXISTS (
        SELECT 1 FROM [dbo].[Budgets]
        WHERE [UserId] = @UserId
            AND [IsActive] = 1
            AND ((@CategoryId IS NULL AND [CategoryId] IS NULL) OR [CategoryId] = @CategoryId)
            AND (
                (@StartDate BETWEEN [StartDate] AND [EndDate])
                OR (@EndDate BETWEEN [StartDate] AND [EndDate])
                OR ([StartDate] BETWEEN @StartDate AND @EndDate)
            )
    )
    BEGIN
        RAISERROR('An active budget already exists for this category and time period.', 16, 1);
        RETURN;
    END

    SET @BudgetId = NEWID();

    -- Calculate initial spent amount from existing transactions
    DECLARE @InitialSpent DECIMAL(18,2) = 0;
    
    SELECT @InitialSpent = ISNULL(SUM([Amount]), 0)
    FROM [dbo].[Transactions]
    WHERE [UserId] = @UserId
        AND [Type] = 2 -- Expense
        AND [IsVoid] = 0
        AND (@CategoryId IS NULL OR [CategoryId] = @CategoryId)
        AND [TransactionDate] BETWEEN @StartDate AND @EndDate;

    INSERT INTO [dbo].[Budgets] (
        [Id], [UserId], [CategoryId], [Name], [Amount], [SpentAmount],
        [Period], [StartDate], [EndDate], [AlertThreshold], [AlertEnabled],
        [RolloverEnabled], [Color], [Notes]
    )
    VALUES (
        @BudgetId, @UserId, @CategoryId, @Name, @Amount, @InitialSpent,
        @Period, @StartDate, @EndDate, @AlertThreshold, @AlertEnabled,
        @RolloverEnabled, @Color, @Notes
    );

    -- Return created budget with category info
    SELECT 
        b.*,
        c.[Name] AS CategoryName,
        c.[Icon] AS CategoryIcon,
        c.[Color] AS CategoryColor,
        CAST(CASE WHEN b.[Amount] > 0 THEN (b.[SpentAmount] / b.[Amount]) * 100 ELSE 0 END AS DECIMAL(5,2)) AS PercentUsed,
        b.[Amount] - b.[SpentAmount] AS RemainingAmount
    FROM [dbo].[Budgets] b
    LEFT JOIN [dbo].[Categories] c ON b.[CategoryId] = c.[Id]
    WHERE b.[Id] = @BudgetId;
END
GO

-- =====================================================
-- sp_GetBudgetById
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_GetBudgetById]
    @BudgetId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today DATE = GETUTCDATE();

    SELECT 
        b.[Id],
        b.[UserId],
        b.[CategoryId],
        b.[Name],
        b.[Amount],
        b.[SpentAmount],
        b.[Period],
        b.[StartDate],
        b.[EndDate],
        b.[AlertThreshold],
        b.[AlertEnabled],
        b.[RolloverEnabled],
        b.[RolloverAmount],
        b.[Color],
        b.[Notes],
        b.[IsActive],
        b.[CreatedAt],
        b.[UpdatedAt],
        c.[Name] AS CategoryName,
        c.[Icon] AS CategoryIcon,
        c.[Color] AS CategoryColor,
        CAST(CASE WHEN b.[Amount] > 0 THEN (b.[SpentAmount] / b.[Amount]) * 100 ELSE 0 END AS DECIMAL(5,2)) AS PercentUsed,
        b.[Amount] - b.[SpentAmount] AS RemainingAmount,
        CASE 
            WHEN @Today < b.[StartDate] THEN 'Upcoming'
            WHEN @Today > b.[EndDate] THEN 'Expired'
            ELSE 'Active'
        END AS Status,
        DATEDIFF(DAY, @Today, b.[EndDate]) AS DaysRemaining,
        DATEDIFF(DAY, b.[StartDate], b.[EndDate]) + 1 AS TotalDays,
        CASE WHEN b.[SpentAmount] > b.[Amount] THEN 1 ELSE 0 END AS IsOverBudget,
        CASE WHEN (b.[SpentAmount] / b.[Amount]) * 100 >= b.[AlertThreshold] THEN 1 ELSE 0 END AS IsNearLimit
    FROM [dbo].[Budgets] b
    LEFT JOIN [dbo].[Categories] c ON b.[CategoryId] = c.[Id]
    WHERE b.[Id] = @BudgetId AND b.[UserId] = @UserId;
END
GO

-- =====================================================
-- sp_GetBudgets
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_GetBudgets]
    @UserId UNIQUEIDENTIFIER,
    @CategoryId UNIQUEIDENTIFIER = NULL,
    @Period TINYINT = NULL,
    @ActiveOnly BIT = 1,
    @CurrentOnly BIT = 0,
    @PageNumber INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset INT = (@PageNumber - 1) * @PageSize;
    DECLARE @Today DATE = GETUTCDATE();

    -- Get total count
    SELECT COUNT(*) AS TotalCount
    FROM [dbo].[Budgets] b
    WHERE b.[UserId] = @UserId
        AND (@ActiveOnly = 0 OR b.[IsActive] = 1)
        AND (@CategoryId IS NULL OR b.[CategoryId] = @CategoryId)
        AND (@Period IS NULL OR b.[Period] = @Period)
        AND (@CurrentOnly = 0 OR (@Today BETWEEN b.[StartDate] AND b.[EndDate]));

    -- Get budgets with spending details
    SELECT 
        b.[Id],
        b.[UserId],
        b.[CategoryId],
        b.[Name],
        b.[Amount],
        b.[SpentAmount],
        b.[Period],
        b.[StartDate],
        b.[EndDate],
        b.[AlertThreshold],
        b.[AlertEnabled],
        b.[RolloverEnabled],
        b.[RolloverAmount],
        b.[Color],
        b.[Notes],
        b.[IsActive],
        b.[CreatedAt],
        b.[UpdatedAt],
        c.[Name] AS CategoryName,
        c.[Icon] AS CategoryIcon,
        c.[Color] AS CategoryColor,
        CAST(CASE WHEN b.[Amount] > 0 THEN (b.[SpentAmount] / b.[Amount]) * 100 ELSE 0 END AS DECIMAL(5,2)) AS PercentUsed,
        b.[Amount] - b.[SpentAmount] AS RemainingAmount,
        CASE 
            WHEN @Today < b.[StartDate] THEN 'Upcoming'
            WHEN @Today > b.[EndDate] THEN 'Expired'
            ELSE 'Active'
        END AS Status,
        DATEDIFF(DAY, @Today, b.[EndDate]) AS DaysRemaining,
        DATEDIFF(DAY, b.[StartDate], b.[EndDate]) + 1 AS TotalDays,
        DATEDIFF(DAY, b.[StartDate], @Today) + 1 AS DaysElapsed,
        CASE WHEN b.[SpentAmount] > b.[Amount] THEN 1 ELSE 0 END AS IsOverBudget,
        CASE WHEN (b.[SpentAmount] / b.[Amount]) * 100 >= b.[AlertThreshold] THEN 1 ELSE 0 END AS IsNearLimit
    FROM [dbo].[Budgets] b
    LEFT JOIN [dbo].[Categories] c ON b.[CategoryId] = c.[Id]
    WHERE b.[UserId] = @UserId
        AND (@ActiveOnly = 0 OR b.[IsActive] = 1)
        AND (@CategoryId IS NULL OR b.[CategoryId] = @CategoryId)
        AND (@Period IS NULL OR b.[Period] = @Period)
        AND (@CurrentOnly = 0 OR (@Today BETWEEN b.[StartDate] AND b.[EndDate]))
    ORDER BY 
        CASE WHEN @Today BETWEEN b.[StartDate] AND b.[EndDate] THEN 0 ELSE 1 END,
        b.[StartDate] DESC
    OFFSET @Offset ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- =====================================================
-- sp_UpdateBudget
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_UpdateBudget]
    @BudgetId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @Name NVARCHAR(100),
    @Amount DECIMAL(18,2),
    @AlertThreshold DECIMAL(5,2),
    @AlertEnabled BIT,
    @RolloverEnabled BIT,
    @Color CHAR(7),
    @Notes NVARCHAR(500),
    @IsActive BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [dbo].[Budgets]
    SET 
        [Name] = @Name,
        [Amount] = @Amount,
        [AlertThreshold] = @AlertThreshold,
        [AlertEnabled] = @AlertEnabled,
        [RolloverEnabled] = @RolloverEnabled,
        [Color] = @Color,
        [Notes] = @Notes,
        [IsActive] = @IsActive,
        [UpdatedAt] = GETUTCDATE()
    WHERE [Id] = @BudgetId AND [UserId] = @UserId;

    -- Return updated budget
    EXEC [dbo].[sp_GetBudgetById] @BudgetId, @UserId;
END
GO

-- =====================================================
-- sp_DeleteBudget
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_DeleteBudget]
    @BudgetId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM [dbo].[Budgets]
    WHERE [Id] = @BudgetId AND [UserId] = @UserId;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO

-- =====================================================
-- sp_GetBudgetProgress
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_GetBudgetProgress]
    @BudgetId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today DATE = GETUTCDATE();

    -- Get budget details
    SELECT 
        b.[Id],
        b.[Name],
        b.[Amount],
        b.[SpentAmount],
        b.[Amount] - b.[SpentAmount] AS RemainingAmount,
        CAST(CASE WHEN b.[Amount] > 0 THEN (b.[SpentAmount] / b.[Amount]) * 100 ELSE 0 END AS DECIMAL(5,2)) AS PercentUsed,
        b.[StartDate],
        b.[EndDate],
        b.[AlertThreshold],
        CASE WHEN (b.[SpentAmount] / b.[Amount]) * 100 >= b.[AlertThreshold] THEN 1 ELSE 0 END AS IsOverThreshold,
        CASE WHEN b.[SpentAmount] > b.[Amount] THEN 1 ELSE 0 END AS IsOverBudget,
        c.[Name] AS CategoryName
    FROM [dbo].[Budgets] b
    LEFT JOIN [dbo].[Categories] c ON b.[CategoryId] = c.[Id]
    WHERE b.[Id] = @BudgetId AND b.[UserId] = @UserId;

    -- Get daily spending breakdown
    SELECT 
        t.[TransactionDate] AS Date,
        SUM(t.[Amount]) AS Amount
    FROM [dbo].[Transactions] t
    INNER JOIN [dbo].[Budgets] b ON t.[UserId] = b.[UserId]
    WHERE b.[Id] = @BudgetId
        AND b.[UserId] = @UserId
        AND t.[Type] = 2
        AND t.[IsVoid] = 0
        AND (b.[CategoryId] IS NULL OR t.[CategoryId] = b.[CategoryId])
        AND t.[TransactionDate] BETWEEN b.[StartDate] AND b.[EndDate]
    GROUP BY t.[TransactionDate]
    ORDER BY t.[TransactionDate];

    -- Get category breakdown (for overall budgets)
    SELECT 
        c.[Id] AS CategoryId,
        c.[Name] AS CategoryName,
        c.[Color] AS CategoryColor,
        c.[Icon] AS CategoryIcon,
        SUM(t.[Amount]) AS TotalSpent,
        COUNT(*) AS TransactionCount
    FROM [dbo].[Transactions] t
    INNER JOIN [dbo].[Categories] c ON t.[CategoryId] = c.[Id]
    INNER JOIN [dbo].[Budgets] b ON t.[UserId] = b.[UserId]
    WHERE b.[Id] = @BudgetId
        AND b.[UserId] = @UserId
        AND t.[Type] = 2
        AND t.[IsVoid] = 0
        AND t.[TransactionDate] BETWEEN b.[StartDate] AND b.[EndDate]
        AND (b.[CategoryId] IS NULL OR t.[CategoryId] = b.[CategoryId])
    GROUP BY c.[Id], c.[Name], c.[Color], c.[Icon]
    ORDER BY TotalSpent DESC;
END
GO

-- =====================================================
-- sp_CheckBudgetAlerts
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_CheckBudgetAlerts]
    @UserId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today DATE = GETUTCDATE();

    SELECT 
        b.[Id] AS BudgetId,
        b.[UserId],
        b.[Name] AS BudgetName,
        b.[Amount],
        b.[SpentAmount],
        b.[AlertThreshold],
        CAST((b.[SpentAmount] / b.[Amount]) * 100 AS DECIMAL(5,2)) AS PercentUsed,
        b.[Amount] - b.[SpentAmount] AS RemainingAmount,
        c.[Name] AS CategoryName,
        u.[Email],
        u.[FirstName],
        CASE 
            WHEN b.[SpentAmount] > b.[Amount] THEN 'OverBudget'
            WHEN (b.[SpentAmount] / b.[Amount]) * 100 >= b.[AlertThreshold] THEN 'NearLimit'
            ELSE 'Warning'
        END AS AlertType
    FROM [dbo].[Budgets] b
    INNER JOIN [dbo].[Users] u ON b.[UserId] = u.[Id]
    LEFT JOIN [dbo].[Categories] c ON b.[CategoryId] = c.[Id]
    WHERE b.[IsActive] = 1
        AND b.[AlertEnabled] = 1
        AND @Today BETWEEN b.[StartDate] AND b.[EndDate]
        AND (b.[SpentAmount] / b.[Amount]) * 100 >= (b.[AlertThreshold] - 10)
        AND (@UserId IS NULL OR b.[UserId] = @UserId);
END
GO

PRINT 'Budget stored procedures created successfully!';
GO
