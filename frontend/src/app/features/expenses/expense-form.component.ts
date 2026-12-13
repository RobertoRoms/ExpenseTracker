import { Component, effect, inject, input, output } from '@angular/core';
import { AbstractControl, NonNullableFormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { todayIso } from './date-utils';
import { EXPENSE_CATEGORIES, Expense, ExpenseCategory, ExpenseRequest } from './expense.models';

const notBlank = (control: AbstractControl): ValidationErrors | null =>
  typeof control.value === 'string' && control.value.trim().length === 0 ? { required: true } : null;

const notInFuture = (control: AbstractControl): ValidationErrors | null =>
  control.value && control.value > todayIso() ? { future: true } : null;

/**
 * Create/edit form. Client-side rules mirror the API rules for fast feedback;
 * the API remains the source of truth and its errors are shown by the parent.
 */
@Component({
  selector: 'app-expense-form',
  imports: [ReactiveFormsModule],
  templateUrl: './expense-form.component.html',
})
export class ExpenseFormComponent {
  readonly expense = input<Expense | null>(null);
  readonly busy = input(false);
  readonly saved = output<ExpenseRequest>();
  readonly cancelled = output<void>();

  protected readonly categories = EXPENSE_CATEGORIES;
  protected readonly maxDate = todayIso();

  protected readonly form = inject(NonNullableFormBuilder).group({
    description: ['', [Validators.required, Validators.maxLength(200), notBlank]],
    amount: [null as number | null, [Validators.required, Validators.min(0.01)]],
    category: ['Food' as ExpenseCategory, Validators.required],
    date: [todayIso(), [Validators.required, notInFuture]],
  });

  constructor() {
    // Load the selected expense (edit mode) or reset to defaults (create mode).
    effect(() => {
      const expense = this.expense();
      this.form.reset(
        expense
          ? { description: expense.description, amount: expense.amount, category: expense.category, date: expense.date }
          : { description: '', amount: null, category: 'Food', date: todayIso() },
      );
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saved.emit({
      description: value.description.trim(),
      amount: Number(value.amount),
      category: value.category,
      date: value.date,
    });
  }

  protected showError(control: 'description' | 'amount' | 'date', error: string): boolean {
    const field = this.form.controls[control];
    return field.touched && field.hasError(error);
  }
}
