-- =====================================================
-- Seed Data for Expense Tracker
-- =====================================================

USE ExpenseTrackerDB;
GO

-- Insert default system categories
IF NOT EXISTS (SELECT 1 FROM [dbo].[Categories] WHERE [IsSystem] = 1)
BEGIN
    -- Income Categories
    INSERT INTO [dbo].[Categories] ([Id], [Name], [Description], [Icon], [Color], [Type], [IsSystem], [SortOrder])
    VALUES 
        (NEWID(), 'Salary', 'Regular employment income', 'briefcase', '#4CAF50', 1, 1, 1),
        (NEWID(), 'Freelance', 'Freelance and contract work', 'laptop', '#8BC34A', 1, 1, 2),
        (NEWID(), 'Investment', 'Investment returns and dividends', 'trending-up', '#00BCD4', 1, 1, 3),
        (NEWID(), 'Gifts', 'Money received as gifts', 'gift', '#E91E63', 1, 1, 4),
        (NEWID(), 'Other Income', 'Miscellaneous income', 'plus-circle', '#9E9E9E', 1, 1, 5);

    -- Expense Categories
    INSERT INTO [dbo].[Categories] ([Id], [Name], [Description], [Icon], [Color], [Type], [IsSystem], [SortOrder])
    VALUES 
        (NEWID(), 'Food & Dining', 'Groceries and restaurants', 'coffee', '#FF9800', 2, 1, 10),
        (NEWID(), 'Transportation', 'Gas, public transit, car expenses', 'car', '#795548', 2, 1, 11),
        (NEWID(), 'Housing', 'Rent, mortgage, utilities', 'home', '#607D8B', 2, 1, 12),
        (NEWID(), 'Utilities', 'Electric, water, gas, internet', 'zap', '#FFC107', 2, 1, 13),
        (NEWID(), 'Healthcare', 'Medical, dental, pharmacy', 'activity', '#F44336', 2, 1, 14),
        (NEWID(), 'Entertainment', 'Movies, games, subscriptions', 'film', '#9C27B0', 2, 1, 15),
        (NEWID(), 'Shopping', 'Clothing, electronics, general', 'shopping-bag', '#3F51B5', 2, 1, 16),
        (NEWID(), 'Education', 'Courses, books, supplies', 'book', '#2196F3', 2, 1, 17),
        (NEWID(), 'Personal Care', 'Grooming, gym, wellness', 'heart', '#E91E63', 2, 1, 18),
        (NEWID(), 'Insurance', 'Health, auto, life insurance', 'shield', '#00BCD4', 2, 1, 19),
        (NEWID(), 'Debt Payments', 'Credit cards, loans', 'credit-card', '#FF5722', 2, 1, 20),
        (NEWID(), 'Savings', 'Savings and investments', 'piggy-bank', '#4CAF50', 2, 1, 21),
        (NEWID(), 'Travel', 'Vacation and trips', 'plane', '#03A9F4', 2, 1, 22),
        (NEWID(), 'Gifts & Donations', 'Gifts given and charitable donations', 'gift', '#673AB7', 2, 1, 23),
        (NEWID(), 'Other Expenses', 'Miscellaneous expenses', 'more-horizontal', '#9E9E9E', 2, 1, 24);

    -- Transfer Category (for internal transfers)
    INSERT INTO [dbo].[Categories] ([Id], [Name], [Description], [Icon], [Color], [Type], [IsSystem], [SortOrder])
    VALUES 
        (NEWID(), 'Transfer', 'Transfer between accounts', 'repeat', '#607D8B', 3, 1, 100);

    PRINT 'Default categories inserted successfully!';
END
ELSE
BEGIN
    PRINT 'System categories already exist. Skipping seed data.';
END
GO
