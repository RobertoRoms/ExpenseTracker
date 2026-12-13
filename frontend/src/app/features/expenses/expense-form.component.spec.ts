import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ExpenseFormComponent } from './expense-form.component';
import { ExpenseRequest } from './expense.models';
import { todayIso } from './date-utils';

describe('ExpenseFormComponent', () => {
  let fixture: ComponentFixture<ExpenseFormComponent>;
  let element: HTMLElement;
  let emitted: ExpenseRequest[];

  const input = (selector: string) => element.querySelector(selector) as HTMLInputElement;

  function type(selector: string, value: string): void {
    const field = input(selector);
    field.value = value;
    field.dispatchEvent(new Event('input'));
  }

  async function submit(): Promise<void> {
    (element.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [ExpenseFormComponent] }).compileComponents();
    fixture = TestBed.createComponent(ExpenseFormComponent);
    element = fixture.nativeElement as HTMLElement;
    emitted = [];
    fixture.componentInstance.saved.subscribe((request) => emitted.push(request));
    await fixture.whenStable();
  });

  it('emits a trimmed request when the form is valid', async () => {
    type('input[formControlName=description]', '  Weekly groceries  ');
    type('input[formControlName=amount]', '125.5');

    await submit();

    expect(emitted).toEqual([
      { description: 'Weekly groceries', amount: 125.5, category: 'Food', date: todayIso() },
    ]);
  });

  it('does not emit and shows errors when required fields are missing', async () => {
    await submit();

    expect(emitted).toHaveLength(0);
    expect(element.textContent).toContain('Description is required.');
    expect(element.textContent).toContain('Amount is required.');
  });

  it('rejects a non-positive amount', async () => {
    type('input[formControlName=description]', 'Lunch');
    type('input[formControlName=amount]', '0');

    await submit();

    expect(emitted).toHaveLength(0);
    expect(element.textContent).toContain('Amount must be greater than zero.');
  });

  it('rejects a date in the future', async () => {
    type('input[formControlName=description]', 'Lunch');
    type('input[formControlName=amount]', '10');
    type('input[formControlName=date]', '2999-01-01');

    await submit();

    expect(emitted).toHaveLength(0);
    expect(element.textContent).toContain('Date cannot be in the future.');
  });

  it('prefills the form in edit mode', async () => {
    fixture.componentRef.setInput('expense', {
      id: '1', description: 'Taxi', amount: 80, category: 'Transport', date: '2026-12-01',
    });
    await fixture.whenStable();

    expect(input('input[formControlName=description]').value).toBe('Taxi');
    expect(element.querySelector('h2')?.textContent).toContain('Edit expense');
  });
});
