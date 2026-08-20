import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ErrorPageComponent } from './error-page.component';

describe('ErrorPageComponent', () => {
  let fixture: ComponentFixture<ErrorPageComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [ErrorPageComponent] }).compileComponents();
    fixture = TestBed.createComponent(ErrorPageComponent);
  });

  it('renders a default friendly message with no internal detail', () => {
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Something went wrong');
    expect(text).not.toContain('Exception');
    expect(text).not.toContain('at System.');
  });

  it('renders the correlation id when provided', () => {
    fixture.componentRef.setInput('correlationId', 'abc-123');
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('abc-123');
  });

  it('omits the correlation id line when not provided', () => {
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.error-page__correlation-id')).toBeNull();
  });
});
