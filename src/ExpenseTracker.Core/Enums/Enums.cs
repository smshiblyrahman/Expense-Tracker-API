namespace ExpenseTracker.Core.Enums;

public enum TransactionType : byte
{
    Income = 1,
    Expense = 2,
    Transfer = 3
}

public enum AccountType : byte
{
    Cash = 1,
    Bank = 2,
    CreditCard = 3,
    Investment = 4,
    Loan = 5
}

public enum CategoryType : byte
{
    Income = 1,
    Expense = 2,
    Both = 3
}

public enum BudgetPeriod : byte
{
    Daily = 1,
    Weekly = 2,
    Monthly = 3,
    Quarterly = 4,
    Yearly = 5,
    Custom = 6
}

public enum RecurrenceType : byte
{
    Daily = 1,
    Weekly = 2,
    Biweekly = 3,
    Monthly = 4,
    Quarterly = 5,
    Yearly = 6
}

public enum NotificationType : byte
{
    BudgetAlert = 1,
    RecurringReminder = 2,
    GoalProgress = 3,
    System = 4
}

public enum GoalPriority : byte
{
    High = 1,
    Medium = 2,
    Low = 3
}
