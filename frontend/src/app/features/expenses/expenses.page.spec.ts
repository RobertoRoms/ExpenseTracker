import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Expense } from './expense.models';
import { ExpensesPage } from './expenses.page';

describe('ExpensesPage', () => {
  let fixture: ComponentFixture<ExpensesPage>;
  let backend: HttpTestingController;
  let element: HTMLElement;

  const expenses: Expense[] = [
    { id: '1', description: 'Older lunch', amount: 100, category: 'Food', date: '2026-12-01' },
    { id: '2', description: 'Newer taxi', amount: 50.5, category: 'Transport', date: '2026-12-10' },
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ExpensesPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    backend = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ExpensesPage);
    element = fixture.nativeElement as HTMLElement;
    backend.expectOne('/api/expenses').flush(expenses);
    await fixture.whenStable();
  });

  afterEach(() => backend.verify());

  it('lists expenses newest first and shows the total', () => {
    const descriptions = [...element.querySelectorAll('.expense-description')].map((e) => e.textContent?.trim());

    expect(descriptions).toEqual(['Newer taxi', 'Older lunch']);
    expect(element.querySelector('[data-testid=total]')?.textContent).toContain('150.50');
  });

  it('filters by category and recalculates the total', async () => {
    const select = element.querySelector('.toolbar select') as HTMLSelectElement;
    select.value = 'Transport';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    expect(element.querySelectorAll('.expense')).toHaveLength(1);
    expect(element.querySelector('[data-testid=total]')?.textContent).toContain('50.50');
  });

  it('asks for confirmation before deleting', async () => {
    const deleteButton = () =>
      [...element.querySelectorAll('.expense')][0].querySelectorAll('button')[1] as HTMLButtonElement;

    deleteButton().click();
    await fixture.whenStable();
    backend.expectNone('/api/expenses/2');
    expect(deleteButton().textContent).toContain('Confirm delete');

    deleteButton().click();
    backend.expectOne({ method: 'DELETE', url: '/api/expenses/2' }).flush(null, { status: 204, statusText: 'No Content' });
    await fixture.whenStable();

    expect(element.querySelectorAll('.expense')).toHaveLength(1);
  });
});
