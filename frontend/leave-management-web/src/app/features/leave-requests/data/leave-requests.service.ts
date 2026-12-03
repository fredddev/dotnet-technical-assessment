import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { LeaveBalance, LeaveRequest, LeaveRequestInput, LeaveStatus } from './leave-request.models';

const BASE_URL = '/api/leave-requests';

@Injectable({ providedIn: 'root' })
export class LeaveRequestsService {
  private readonly http = inject(HttpClient);

  list(status?: LeaveStatus | null): Observable<LeaveRequest[]> {
    const params = status ? new HttpParams().set('status', status) : undefined;
    return this.http.get<LeaveRequest[]>(BASE_URL, { params });
  }

  getById(id: string): Observable<LeaveRequest> {
    return this.http.get<LeaveRequest>(`${BASE_URL}/${id}`);
  }

  getBalance(): Observable<LeaveBalance> {
    return this.http.get<LeaveBalance>(`${BASE_URL}/balance`);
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
