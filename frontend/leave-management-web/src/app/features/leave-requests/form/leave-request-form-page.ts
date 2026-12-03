import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router, RouterLink } from '@angular/router';
import { Observable, map } from 'rxjs';
import { applyFieldErrors, toApiError } from '../../../core/http/problem-details';
import { fromDateOnly, toDateOnly } from '../../../shared/date-only';
import { LEAVE_TYPES, LeaveRequestInput, LeaveType } from '../data/leave-request.models';
import { LeaveRequestsService } from '../data/leave-requests.service';

@Component({
  selector: 'app-leave-request-form-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
  ],
  providers: [provideNativeDateAdapter()],
  templateUrl: './leave-request-form-page.html',
  styleUrl: './leave-request-form-page.scss',
})
export class LeaveRequestFormPage implements OnInit {
  private readonly service = inject(LeaveRequestsService);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);

  // Bound from the route (:id/edit) by withComponentInputBinding(). Undefined when creating.
  readonly id = input<string>();

  protected readonly types = LEAVE_TYPES;
  protected readonly maxReasonLength = 500;
  protected readonly isEdit = computed(() => this.id() !== undefined);
  protected readonly loading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    type: ['Vacation' as LeaveType, Validators.required],
    startDate: [null as Date | null, Validators.required],
    endDate: [null as Date | null, Validators.required],
    reason: ['', Validators.maxLength(this.maxReasonLength)],
  });

  ngOnInit(): void {
    const id = this.id();
    if (id === undefined) {
      return;
    }

    this.loading.set(true);
    this.service.getById(id).subscribe({
      next: (request) => {
        this.form.setValue({
          type: request.type,
          startDate: fromDateOnly(request.startDate),
          endDate: fromDateOnly(request.endDate),
          reason: request.reason ?? '',
        });
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.errorMessage.set(toApiError(error).message);
        this.loading.set(false);
      },
    });
  }

  protected submit(): void {
    const { type, startDate, endDate, reason } = this.form.getRawValue();
    if (this.form.invalid || startDate === null || endDate === null) {
      this.form.markAllAsTouched();
      return;
    }

    const input: LeaveRequestInput = {
      type,
      startDate: toDateOnly(startDate),
      endDate: toDateOnly(endDate),
      reason: reason.trim() || null,
    };
    const id = this.id();
    const save$: Observable<void> =
      id === undefined ? this.service.create(input).pipe(map(() => undefined)) : this.service.update(id, input);

    this.submitting.set(true);
    this.errorMessage.set(null);
    save$.subscribe({
      next: () => {
        this.snackBar.open(id === undefined ? 'Leave request created' : 'Leave request updated', 'Close', {
          duration: 3000,
        });
        void this.router.navigateByUrl('/leave-requests');
      },
      error: (error: unknown) => {
        const apiError = toApiError(error);
        applyFieldErrors(this.form, apiError.fieldErrors);
        this.errorMessage.set(apiError.message);
        this.submitting.set(false);
      },
    });
  }
}
