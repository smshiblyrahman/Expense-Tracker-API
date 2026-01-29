USE ExpenseTrackerDB;
GO

-- =====================================================
-- sp_GetDashboardSummary
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_GetDashboardSummary]
    @UserId UNIQUEIDENTIFIER,
    @StartDate DATE = NULL,
    @EndDate DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- Default to current month if not specified
    IF @StartDate IS NULL
        SET @StartDate = DATEADD(DAY, 1, EOMONTH(GETUTCDATE(), -1));
    IF @EndDate IS NULL
        SET @EndDate = EOMONTH(GETUTCDATE());

    -- Income vs Expense Summary
    SELECT 
        ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) AS TotalIncome,
        ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS TotalExpenses,
        ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) - 
        ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS NetSavings,
        COUNT(*) AS TotalTransactions
    FROM [dbo].[Transactions]
    WHERE [UserId] = @UserId
        AND [IsVoid] = 0
        AND [TransactionDate] BETWEEN @StartDate AND @EndDate;

    -- Account Balances
    SELECT 
        [Id],
        [Name],
        [Type],
        [Currency],
        [CurrentBalance],
        [Icon],
        [Color]
    FROM [dbo].[Accounts]
    WHERE [UserId] = @UserId AND [IsActive] = 1
    ORDER BY [SortOrder], [Name];

    -- Top Expense Categories
    SELECT TOP 5
        c.[Id] AS CategoryId,
        c.[Name] AS CategoryName,
        c.[Color] AS CategoryColor,
        c.[Icon] AS CategoryIcon,
        SUM(t.[Amount]) AS TotalAmount,
        COUNT(*) AS TransactionCount
    FROM [dbo].[Transactions] t
    INNER JOIN [dbo].[Categories] c ON t.[CategoryId] = c.[Id]
    WHERE t.[UserId] = @UserId
        AND t.[Type] = 2
        AND t.[IsVoid] = 0
        AND t.[TransactionDate] BETWEEN @StartDate AND @EndDate
    GROUP BY c.[Id], c.[Name], c.[Color], c.[Icon]
    ORDER BY TotalAmount DESC;

    -- Active Budgets Status
    SELECT 
        b.[Id],
        b.[Name],
        b.[Amount],
        b.[SpentAmount],
        CAST((b.[SpentAmount] / b.[Amount]) * 100 AS DECIMAL(5,2)) AS PercentUsed,
        b.[Amount] - b.[SpentAmount] AS RemainingAmount,
        c.[Name] AS CategoryName,
        c.[Color] AS CategoryColor
    FROM [dbo].[Budgets] b
    LEFT JOIN [dbo].[Categories] c ON b.[CategoryId] = c.[Id]
    WHERE b.[UserId] = @UserId
        AND b.[IsActive] = 1
        AND GETUTCDATE() BETWEEN b.[StartDate] AND b.[EndDate]
    ORDER BY (b.[SpentAmount] / b.[Amount]) DESC;

    -- Recent Transactions
    SELECT TOP 5
        t.[Id],
        t.[Type],
        t.[Amount],
        t.[Description],
        t.[TransactionDate],
        c.[Name] AS CategoryName,
        c.[Icon] AS CategoryIcon,
        c.[Color] AS CategoryColor,
        a.[Name] AS AccountName
    FROM [dbo].[Transactions] t
    INNER JOIN [dbo].[Categories] c ON t.[CategoryId] = c.[Id]
    INNER JOIN [dbo].[Accounts] a ON t.[AccountId] = a.[Id]
    WHERE t.[UserId] = @UserId AND t.[IsVoid] = 0
    ORDER BY t.[TransactionDate] DESC, t.[CreatedAt] DESC;

    -- Upcoming Recurring Transactions
    SELECT TOP 5
        r.[Id],
        r.[Type],
        r.[Amount],
        r.[Description],
        r.[NextOccurrence],
        c.[Name] AS CategoryName,
        a.[Name] AS AccountName
    FROM [dbo].[RecurringTransactions] r
    INNER JOIN [dbo].[Categories] c ON r.[CategoryId] = c.[Id]
    INNER JOIN [dbo].[Accounts] a ON r.[AccountId] = a.[Id]
    WHERE r.[UserId] = @UserId
        AND r.[IsActive] = 1
        AND r.[NextOccurrence] >= GETUTCDATE()
    ORDER BY r.[NextOccurrence];
END
GO

-- =====================================================
-- sp_GetIncomeExpenseReport
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_GetIncomeExpenseReport]
    @UserId UNIQUEIDENTIFIER,
    @StartDate DATE,
    @EndDate DATE,
    @GroupBy NVARCHAR(20) = 'Month' -- Day, Week, Month, Year
AS
BEGIN
    SET NOCOUNT ON;

    IF @GroupBy = 'Day'
    BEGIN
        SELECT 
            [TransactionDate] AS Period,
            FORMAT([TransactionDate], 'yyyy-MM-dd') AS PeriodLabel,
            NULL AS PeriodName,
            ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) AS Income,
            ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS Expenses,
            ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) - 
            ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS NetAmount
        FROM [dbo].[Transactions]
        WHERE [UserId] = @UserId
            AND [IsVoid] = 0
            AND [TransactionDate] BETWEEN @StartDate AND @EndDate
        GROUP BY [TransactionDate]
        ORDER BY [TransactionDate];
    END
    ELSE IF @GroupBy = 'Week'
    BEGIN
        SELECT 
            DATEADD(DAY, -(DATEPART(WEEKDAY, [TransactionDate]) - 1), [TransactionDate]) AS Period,
            FORMAT(DATEADD(DAY, -(DATEPART(WEEKDAY, [TransactionDate]) - 1), [TransactionDate]), 'yyyy-MM-dd') AS PeriodLabel,
            NULL AS PeriodName,
            ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) AS Income,
            ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS Expenses,
            ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) - 
            ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS NetAmount
        FROM [dbo].[Transactions]
        WHERE [UserId] = @UserId
            AND [IsVoid] = 0
            AND [TransactionDate] BETWEEN @StartDate AND @EndDate
        GROUP BY DATEADD(DAY, -(DATEPART(WEEKDAY, [TransactionDate]) - 1), [TransactionDate])
        ORDER BY Period;
    END
    ELSE IF @GroupBy = 'Month'
    BEGIN
        SELECT 
            DATEFROMPARTS(YEAR([TransactionDate]), MONTH([TransactionDate]), 1) AS Period,
            FORMAT([TransactionDate], 'yyyy-MM') AS PeriodLabel,
            DATENAME(MONTH, [TransactionDate]) + ' ' + CAST(YEAR([TransactionDate]) AS VARCHAR) AS PeriodName,
            ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) AS Income,
            ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS Expenses,
            ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) - 
            ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS NetAmount
        FROM [dbo].[Transactions]
        WHERE [UserId] = @UserId
            AND [IsVoid] = 0
            AND [TransactionDate] BETWEEN @StartDate AND @EndDate
        GROUP BY DATEFROMPARTS(YEAR([TransactionDate]), MONTH([TransactionDate]), 1),
                 FORMAT([TransactionDate], 'yyyy-MM'),
                 DATENAME(MONTH, [TransactionDate]) + ' ' + CAST(YEAR([TransactionDate]) AS VARCHAR)
        ORDER BY Period;
    END
    ELSE -- Year
    BEGIN
        SELECT 
            DATEFROMPARTS(YEAR([TransactionDate]), 1, 1) AS Period,
            CAST(YEAR([TransactionDate]) AS VARCHAR) AS PeriodLabel,
            NULL AS PeriodName,
            ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) AS Income,
            ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS Expenses,
            ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) - 
            ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS NetAmount
        FROM [dbo].[Transactions]
        WHERE [UserId] = @UserId
            AND [IsVoid] = 0
            AND [TransactionDate] BETWEEN @StartDate AND @EndDate
        GROUP BY YEAR([TransactionDate])
        ORDER BY Period;
    END
END
GO

-- =====================================================
-- sp_GetCategoryAnalysis
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_GetCategoryAnalysis]
    @UserId UNIQUEIDENTIFIER,
    @StartDate DATE,
    @EndDate DATE,
    @TransactionType TINYINT = 2 -- 1: Income, 2: Expense
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @TotalAmount DECIMAL(18,2);

    SELECT @TotalAmount = ISNULL(SUM([Amount]), 0)
    FROM [dbo].[Transactions]
    WHERE [UserId] = @UserId
        AND [Type] = @TransactionType
        AND [IsVoid] = 0
        AND [TransactionDate] BETWEEN @StartDate AND @EndDate;

    -- Category breakdown
    SELECT 
        c.[Id] AS CategoryId,
        c.[Name] AS CategoryName,
        c.[Icon] AS CategoryIcon,
        c.[Color] AS CategoryColor,
        ISNULL(SUM(t.[Amount]), 0) AS TotalAmount,
        COUNT(t.[Id]) AS TransactionCount,
        ISNULL(AVG(t.[Amount]), 0) AS AverageAmount,
        CASE WHEN @TotalAmount > 0 
            THEN CAST((ISNULL(SUM(t.[Amount]), 0) / @TotalAmount) * 100 AS DECIMAL(5,2))
            ELSE 0 
        END AS Percentage
    FROM [dbo].[Categories] c
    LEFT JOIN [dbo].[Transactions] t ON c.[Id] = t.[CategoryId]
        AND t.[UserId] = @UserId
        AND t.[Type] = @TransactionType
        AND t.[IsVoid] = 0
        AND t.[TransactionDate] BETWEEN @StartDate AND @EndDate
    WHERE (c.[UserId] = @UserId OR c.[IsSystem] = 1)
        AND c.[Type] IN (@TransactionType, 3)
        AND c.[IsActive] = 1
    GROUP BY c.[Id], c.[Name], c.[Icon], c.[Color]
    HAVING ISNULL(SUM(t.[Amount]), 0) > 0
    ORDER BY TotalAmount DESC;

    -- Monthly trend by category (top 5 categories)
    ;WITH TopCategories AS (
        SELECT TOP 5 c.[Id]
        FROM [dbo].[Categories] c
        INNER JOIN [dbo].[Transactions] t ON c.[Id] = t.[CategoryId]
        WHERE t.[UserId] = @UserId
            AND t.[Type] = @TransactionType
            AND t.[IsVoid] = 0
            AND t.[TransactionDate] BETWEEN @StartDate AND @EndDate
        GROUP BY c.[Id]
        ORDER BY SUM(t.[Amount]) DESC
    )
    SELECT 
        DATEFROMPARTS(YEAR(t.[TransactionDate]), MONTH(t.[TransactionDate]), 1) AS Month,
        c.[Name] AS CategoryName,
        c.[Color] AS CategoryColor,
        SUM(t.[Amount]) AS Amount
    FROM [dbo].[Transactions] t
    INNER JOIN [dbo].[Categories] c ON t.[CategoryId] = c.[Id]
    INNER JOIN TopCategories tc ON c.[Id] = tc.[Id]
    WHERE t.[UserId] = @UserId
        AND t.[Type] = @TransactionType
        AND t.[IsVoid] = 0
        AND t.[TransactionDate] BETWEEN @StartDate AND @EndDate
    GROUP BY DATEFROMPARTS(YEAR(t.[TransactionDate]), MONTH(t.[TransactionDate]), 1),
             c.[Name], c.[Color]
    ORDER BY Month, CategoryName;
END
GO

-- =====================================================
-- sp_GetSpendingTrends
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_GetSpendingTrends]
    @UserId UNIQUEIDENTIFIER,
    @Months INT = 12
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @StartDate DATE = DATEADD(MONTH, -@Months, GETUTCDATE());
    DECLARE @EndDate DATE = GETUTCDATE();

    -- Monthly spending trends
    SELECT 
        DATEFROMPARTS(YEAR([TransactionDate]), MONTH([TransactionDate]), 1) AS Month,
        DATENAME(MONTH, [TransactionDate]) AS MonthName,
        YEAR([TransactionDate]) AS Year,
        ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) AS Income,
        ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS Expenses,
        ISNULL(SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END), 0) - 
        ISNULL(SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END), 0) AS Savings,
        COUNT(CASE WHEN [Type] = 2 THEN 1 END) AS ExpenseTransactions
    FROM [dbo].[Transactions]
    WHERE [UserId] = @UserId
        AND [IsVoid] = 0
        AND [TransactionDate] BETWEEN @StartDate AND @EndDate
    GROUP BY DATEFROMPARTS(YEAR([TransactionDate]), MONTH([TransactionDate]), 1),
             DATENAME(MONTH, [TransactionDate]),
             YEAR([TransactionDate])
    ORDER BY Month;

    -- Day of week analysis
    SELECT 
        DATEPART(WEEKDAY, [TransactionDate]) AS DayOfWeek,
        DATENAME(WEEKDAY, [TransactionDate]) AS DayName,
        AVG([Amount]) AS AvgSpending,
        SUM([Amount]) AS TotalSpending,
        COUNT(*) AS TransactionCount
    FROM [dbo].[Transactions]
    WHERE [UserId] = @UserId
        AND [Type] = 2
        AND [IsVoid] = 0
        AND [TransactionDate] BETWEEN @StartDate AND @EndDate
    GROUP BY DATEPART(WEEKDAY, [TransactionDate]),
             DATENAME(WEEKDAY, [TransactionDate])
    ORDER BY DayOfWeek;

    -- Average monthly metrics
    SELECT 
        AVG(MonthlyIncome) AS AvgMonthlyIncome,
        AVG(MonthlyExpenses) AS AvgMonthlyExpenses,
        AVG(MonthlySavings) AS AvgMonthlySavings,
        CASE WHEN AVG(MonthlyIncome) > 0 
            THEN (AVG(MonthlySavings) / AVG(MonthlyIncome)) * 100 
            ELSE 0 
        END AS SavingsRate
    FROM (
        SELECT 
            DATEFROMPARTS(YEAR([TransactionDate]), MONTH([TransactionDate]), 1) AS Month,
            SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END) AS MonthlyIncome,
            SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END) AS MonthlyExpenses,
            SUM(CASE WHEN [Type] = 1 THEN [Amount] ELSE 0 END) - 
            SUM(CASE WHEN [Type] = 2 THEN [Amount] ELSE 0 END) AS MonthlySavings
        FROM [dbo].[Transactions]
        WHERE [UserId] = @UserId
            AND [IsVoid] = 0
            AND [TransactionDate] BETWEEN @StartDate AND @EndDate
        GROUP BY DATEFROMPARTS(YEAR([TransactionDate]), MONTH([TransactionDate]), 1)
    ) AS MonthlyData;
END
GO

-- =====================================================
-- sp_GetPayeeAnalysis
-- =====================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_GetPayeeAnalysis]
    @UserId UNIQUEIDENTIFIER,
    @StartDate DATE,
    @EndDate DATE,
    @TopN INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    -- Top payees by spending
    SELECT TOP (@TopN)
        ISNULL([Payee], 'Unspecified') AS Payee,
        COUNT(*) AS TransactionCount,
        SUM([Amount]) AS TotalAmount,
        AVG([Amount]) AS AverageAmount,
        MIN([Amount]) AS MinAmount,
        MAX([Amount]) AS MaxAmount,
        MIN([TransactionDate]) AS FirstTransaction,
        MAX([TransactionDate]) AS LastTransaction
    FROM [dbo].[Transactions]
    WHERE [UserId] = @UserId
        AND [Type] = 2
        AND [IsVoid] = 0
        AND [TransactionDate] BETWEEN @StartDate AND @EndDate
    GROUP BY [Payee]
    ORDER BY TotalAmount DESC;
END
GO

PRINT 'Report stored procedures created successfully!';
GO
