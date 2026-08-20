import { Component, input } from '@angular/core';

/**
 * Friendly empty-state display (spec FR-020, SC-005) — e.g., "no places found within this
 * radius", with an optional suggested next step. Reused wherever a list can legitimately be
 * empty (plan.md §13).
 */
@Component({
  selector: 'app-empty-state',
  standalone: true,
  templateUrl: './empty-state.component.html',
  styleUrl: './empty-state.component.scss',
})
export class EmptyStateComponent {
  readonly title = input.required<string>();
  readonly suggestion = input<string | undefined>(undefined);
}
