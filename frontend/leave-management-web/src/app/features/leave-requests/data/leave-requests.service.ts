import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { LeaveBalance, LeaveRequest, LeaveRequestInput, LeaveStatus } from './leave-request.models';

@Injectable({ providedIn: 'root' })
export class LeaveRequestsService {
  list(_status?: LeaveStatus | null): Observable<LeaveRequest[]> {
    throw new Error('Not implemented');
  }

  getById(_id: string): Observable<LeaveRequest> {
    throw new Error('Not implemented');
  }

  getBalance(): Observable<LeaveBalance> {
    throw new Error('Not implemented');
  }

  create(_input: LeaveRequestInput): Observable<LeaveRequest> {
    throw new Error('Not implemented');
  }

  update(_id: string, _input: LeaveRequestInput): Observable<void> {
    throw new Error('Not implemented');
  }

  cancel(_id: string): Observable<void> {
    throw new Error('Not implemented');
  }
}
