// Mirrors the API contract (LeaveRequestDto, LeaveBalanceDto). Enums travel as text.
export type LeaveType = 'Vacation' | 'Sick' | 'Personal';
export type LeaveStatus = 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';

export const LEAVE_TYPES: readonly LeaveType[] = ['Vacation', 'Sick', 'Personal'];
export const LEAVE_STATUSES: readonly LeaveStatus[] = ['Pending', 'Approved', 'Rejected', 'Cancelled'];

export interface LeaveRequest {
  id: string;
  type: LeaveType;
  startDate: string;
  endDate: string;
  reason: string | null;
  status: LeaveStatus;
}

// The same fields for create and update (CreateLeaveRequestRequest / UpdateLeaveRequestRequest).
export interface LeaveRequestInput {
  type: LeaveType;
  startDate: string;
  endDate: string;
  reason: string | null;
}

export interface LeaveBalance {
  year: number;
  allowed: number;
  used: number;
  remaining: number;
}
