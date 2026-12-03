import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { filter, switchMap } from 'rxjs';
import { ConfirmDialog, ConfirmDialogData } from '../../../shared/confirm-dialog';
import { toApiError } from '../../../core/http/problem-details';
import { DateOnlyPipe } from '../../../shared/date-only.pipe';
import { StatusBadge } from '../../../shared/status-badge';
import { LEAVE_STATUSES, LeaveBalance, LeaveRequest, LeaveStatus } from '../data/leave-request.models';
import { LeaveRequestsService } from '../data/leave-requests.service';

@Component({
  selector: 'app-leave-requests-page',
  imports: [
    NgTemplateOutlet,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatIconModule,
    MatProgressBarModule,
    MatSelectModule,
    MatTableModule,
    MatTooltipModule,
    DateOnlyPipe,
    StatusBadge,
  ],
  templateUrl: './leave-requests-page.html',
  styleUrl: './leave-requests-page.scss',
})
export class LeaveRequestsPage {
  private readonly service = inject(LeaveRequestsService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly statuses = LEAVE_STATUSES;
  protected readonly columns = ['type', 'dates', 'reason', 'status', 'actions'];

  protected readonly statusFilter = signal<LeaveStatus | null>(null);
  protected readonly requests = signal<LeaveRequest[]>([]);
  protected readonly balance = signal<LeaveBalance | null>(null);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly usedPercent = computed(() => {
    const balance = this.balance();
    return balance && balance.allowed > 0 ? Math.min(100, (balance.used / balance.allowed) * 100) : 0;
  });

  constructor() {
    this.load();
  }

  protected onStatusChange(status: LeaveStatus | null): void {
    this.statusFilter.set(status);
    this.loadRequests();
  }

  protected cancel(request: LeaveRequest): void {
    this.dialog
      .open<ConfirmDialog, ConfirmDialogData, boolean>(ConfirmDialog, {
        data: {
          title: 'Cancel leave request?',
          message: `Your ${request.type.toLowerCase()} request will be cancelled. This cannot be undone.`,
          confirmText: 'Cancel request',
          cancelText: 'Keep it',
        },
      })
      .afterClosed()
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => this.service.cancel(request.id)),
      )
      .subscribe({
        next: () => {
          this.snackBar.open('Leave request cancelled', 'Close', { duration: 3000 });
          this.load();
        },
        error: (error: unknown) => this.errorMessage.set(toApiError(error).message),
      });
  }

  protected load(): void {
    this.loadRequests();
    this.service.getBalance().subscribe({
      next: (balance) => this.balance.set(balance),
      error: (error: unknown) => this.errorMessage.set(toApiError(error).message),
    });
  }

  private loadRequests(): void {
    this.loading.set(true);
    this.service.list(this.statusFilter()).subscribe({
      next: (requests) => {
        this.requests.set(requests);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.errorMessage.set(toApiError(error).message);
        this.loading.set(false);
      },
    });
  }
}
