import { Component, input } from '@angular/core';

/**
 * User-friendly error display (spec FR-022, SC-006): never shows raw exception text or stack
 * traces, always shows a correlation id the user can share with support. Used both for
 * unexpected-failure pages and inline API error surfaces (plan.md §13).
 */
@Component({
  selector: 'app-error-page',
  standalone: true,
  templateUrl: './error-page.component.html',
  styleUrl: './error-page.component.scss',
})
export class ErrorPageComponent {
  readonly message = input<string>(
    'Something went wrong. Please try again, and share the reference code below if you contact support.',
  );
  readonly correlationId = input<string | undefined>(undefined);
}
