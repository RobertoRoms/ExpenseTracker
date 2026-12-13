using ExpenseTracker.Application.Common;
using ExpenseTracker.Domain.Expenses;

namespace ExpenseTracker.Application.Expenses;

/// <summary>
/// Expense use cases. Every operation is scoped to the calling user: an expense owned by
/// someone else is reported as "not found" so its existence is never revealed.
/// </summary>
public sealed class ExpenseService(IExpenseRepository repository, IClock clock)
{
    private const string NotFoundMessage = "Expense not found.";

    public async Task<OperationResult<ExpenseDto>> CreateAsync(
        Guid userId, ExpenseRequest request, CancellationToken cancellationToken = default)
    {
        var created = Expense.Create(
            userId, request.Description, request.Amount, request.Category, request.Date, clock.Today);

        if (!created.IsSuccess)
            return OperationResult<ExpenseDto>.Failure(ErrorType.Validation, created.Error);

        await repository.AddAsync(created.Value!, cancellationToken);
        return OperationResult<ExpenseDto>.Success(ExpenseDto.FromEntity(created.Value!));
    }

    public async Task<OperationResult<ExpenseDto>> GetAsync(
        Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var expense = await FindOwnedAsync(userId, id, cancellationToken);

        return expense is null
            ? OperationResult<ExpenseDto>.Failure(ErrorType.NotFound, NotFoundMessage)
            : OperationResult<ExpenseDto>.Success(ExpenseDto.FromEntity(expense));
    }

    public async Task<OperationResult<IReadOnlyList<ExpenseDto>>> ListAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        var expenses = await repository.ListByUserAsync(userId, cancellationToken);
        IReadOnlyList<ExpenseDto> dtos = expenses.Select(ExpenseDto.FromEntity).ToList();
        return OperationResult<IReadOnlyList<ExpenseDto>>.Success(dtos);
    }

    public async Task<OperationResult<ExpenseDto>> UpdateAsync(
        Guid userId, Guid id, ExpenseRequest request, CancellationToken cancellationToken = default)
    {
        var expense = await FindOwnedAsync(userId, id, cancellationToken);
        if (expense is null)
            return OperationResult<ExpenseDto>.Failure(ErrorType.NotFound, NotFoundMessage);

        var updated = expense.Update(
            request.Description, request.Amount, request.Category, request.Date, clock.Today);

        if (!updated.IsSuccess)
            return OperationResult<ExpenseDto>.Failure(ErrorType.Validation, updated.Error);

        await repository.UpdateAsync(expense, cancellationToken);
        return OperationResult<ExpenseDto>.Success(ExpenseDto.FromEntity(expense));
    }

    public async Task<OperationResult<bool>> DeleteAsync(
        Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var expense = await FindOwnedAsync(userId, id, cancellationToken);
        if (expense is null)
            return OperationResult<bool>.Failure(ErrorType.NotFound, NotFoundMessage);

        await repository.DeleteAsync(expense.Id, cancellationToken);
        return OperationResult<bool>.Success(true);
    }

    private async Task<Expense?> FindOwnedAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var expense = await repository.GetByIdAsync(id, cancellationToken);
        return expense is not null && expense.UserId == userId ? expense : null;
    }
}
