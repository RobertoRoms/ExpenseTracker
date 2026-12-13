namespace ExpenseTracker.Application.Common;

/// <summary>Abstraction over the system clock so time-based rules stay testable.</summary>
public interface IClock
{
    DateOnly Today { get; }
}
