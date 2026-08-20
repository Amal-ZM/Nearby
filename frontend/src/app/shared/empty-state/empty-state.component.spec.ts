import { ComponentFixture, TestBed } from '@angular/core/testing';
import { EmptyStateComponent } from './empty-state.component';

describe('EmptyStateComponent', () => {
  let fixture: ComponentFixture<EmptyStateComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [EmptyStateComponent] }).compileComponents();
    fixture = TestBed.createComponent(EmptyStateComponent);
  });

  it('renders the required title', () => {
    fixture.componentRef.setInput('title', 'No places found nearby');
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('No places found nearby');
  });

  it('renders a suggestion when provided', () => {
    fixture.componentRef.setInput('title', 'No places found nearby');
    fixture.componentRef.setInput('suggestion', 'Try broadening your search radius.');
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Try broadening your search radius.');
  });

  it('omits the suggestion element when not provided', () => {
    fixture.componentRef.setInput('title', 'No places found nearby');
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.empty-state__suggestion')).toBeNull();
  });
});
