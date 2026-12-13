using ExpenseTracker.Api.Http;
using ExpenseTracker.Application.Expenses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Controllers;

/// <summary>CRUD for the authenticated user's expenses. Thin: all rules live in <see cref="ExpenseService"/>.</summary>
[ApiController]
[Route("api/expenses")]
[Authorize]
public sealed class ExpensesController(ExpenseService expenses) : ControllerBase
{
    private const string GetByIdRoute = "GetExpenseById";

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ExpenseDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExpenseDto>>> List(CancellationToken cancellationToken)
    {
        var result = await expenses.ListAsync(User.GetUserId(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [HttpGet("{id:guid}", Name = GetByIdRoute)]
    [ProducesResponseType<ExpenseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExpenseDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await expenses.GetAsync(User.GetUserId(), id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [HttpPost]
    [ProducesResponseType<ExpenseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ExpenseDto>> Create(ExpenseRequest request, CancellationToken cancellationToken)
    {
        var result = await expenses.CreateAsync(User.GetUserId(), request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtRoute(GetByIdRoute, new { id = result.Value!.Id }, result.Value)
            : this.ToProblem(result);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ExpenseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExpenseDto>> Update(Guid id, ExpenseRequest request, CancellationToken cancellationToken)
    {
        var result = await expenses.UpdateAsync(User.GetUserId(), id, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await expenses.DeleteAsync(User.GetUserId(), id, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result);
    }
}
