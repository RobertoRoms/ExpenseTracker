import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { errorMessage } from '../../core/http/error-message';
import { ExpenseFormComponent } from './expense-form.component';
import { EXPENSE_CATEGORIES, Expense, ExpenseCategory, ExpenseRequest } from './expense.models';
import { ExpenseService } from './expense.service';

type CategoryFilter = ExpenseCategory | 'All';

const byNewestFirst = (a: Expense, b: Expense) => b.date.localeCompare(a.date);

@Component({
  selector: 'app-expenses-page',
  imports: [CurrencyPipe, DatePipe, ExpenseFormComponent],
  templateUrl: './expenses.page.html',
})
export class ExpensesPage {
  private readonly expenseService = inject(ExpenseService);

  protected readonly categories = EXPENSE_CATEGORIES;
  protected readonly expenses = signal<Expense[]>([]);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly formOpen = signal(false);
  protected readonly editing = signal<Expense | null>(null);
  protected readonly pendingDeleteId = signal<string | null>(null);
  protected readonly filter = signal<CategoryFilter>('All');

  protected readonly visibleExpenses = computed(() => {
    const filter = this.filter();
    return filter === 'All' ? this.expenses() : this.expenses().filter((e) => e.category === filter);
  });

  protected readonly total = computed(() =>
    this.visibleExpenses().reduce((sum, expense) => sum + expense.amount, 0),
  );

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.expenseService.list().subscribe({
      next: (expenses) => {
        this.expenses.set([...expenses].sort(byNewestFirst));
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.error.set(errorMessage(err, 'Could not load your expenses.'));
        this.loading.set(false);
      },
    });
  }

  protected openCreate(): void {
    this.editing.set(null);
    this.error.set(null);
    this.formOpen.set(true);
  }

  protected openEdit(expense: Expense): void {
    this.editing.set(expense);
    this.error.set(null);
    this.formOpen.set(true);
  }

  protected closeForm(): void {
    this.formOpen.set(false);
    this.editing.set(null);
  }

  protected save(request: ExpenseRequest): void {
    const editing = this.editing();
    const call = editing
      ? this.expenseService.update(editing.id, request)
      : this.expenseService.create(request);

    this.saving.set(true);
    this.error.set(null);
    call.subscribe({
      next: (saved) => {
        this.expenses.update((list) =>
          [...list.filter((e) => e.id !== saved.id), saved].sort(byNewestFirst),
        );
        this.saving.set(false);
        this.closeForm();
      },
      error: (err: unknown) => {
        this.error.set(errorMessage(err, 'Could not save the expense.'));
        this.saving.set(false);
      },
    });
  }

  /** Two-step delete: the first click asks for confirmation, the second one deletes. */
  protected remove(expense: Expense): void {
    if (this.pendingDeleteId() !== expense.id) {
      this.pendingDeleteId.set(expense.id);
      return;
    }

    this.pendingDeleteId.set(null);
    this.expenseService.delete(expense.id).subscribe({
      next: () => this.expenses.update((list) => list.filter((e) => e.id !== expense.id)),
      error: (err: unknown) => this.error.set(errorMessage(err, 'Could not delete the expense.')),
    });
  }

  protected setFilter(value: string): void {
    this.filter.set(value as CategoryFilter);
  }
}
