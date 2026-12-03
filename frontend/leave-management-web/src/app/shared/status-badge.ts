import { Component, input } from '@angular/core';
import { LeaveStatus } from '../features/leave-requests/data/leave-request.models';

@Component({
  selector: 'app-status-badge',
  template: `<span class="badge" [attr.data-status]="status()">{{ status() }}</span>`,
  styles: `
    .badge {
      display: inline-block;
      padding: 2px 10px;
      border-radius: 999px;
      font: var(--mat-sys-label-medium);
    }
    .badge[data-status='Pending'] { background: #fff1c2; color: #5c4400; }
    .badge[data-status='Approved'] { background: #d6f5dd; color: #0f5223; }
    .badge[data-status='Rejected'] { background: #fde0de; color: #8c1d18; }
    .badge[data-status='Cancelled'] { background: #e8e8ec; color: #45464f; }
  `,
})
export class StatusBadge {
  readonly status = input.required<LeaveStatus>();
}
