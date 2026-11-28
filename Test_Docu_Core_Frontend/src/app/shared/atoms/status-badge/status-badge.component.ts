import { Component, computed, input } from '@angular/core';
import { MatChipsModule } from '@angular/material/chips';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  imports: [MatChipsModule],
  templateUrl: './status-badge.component.html',
  styleUrl: './status-badge.component.scss',
})
export class StatusBadgeComponent {
  readonly status = input.required<string>();
  readonly label = input<string>();

  readonly colorClass = computed(() => {
    switch (this.status().toLowerCase()) {
      case 'published':
      case 'active':
      case 'success':
        return 'badge-success';
      case 'draft':
      case 'pending':
        return 'badge-warning';
      case 'superseded':
      case 'info':
        return 'badge-info';
      default:
        return 'badge-default';
    }
  });
}
