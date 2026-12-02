# User Story: Manage my leave requests

*As an employee, I want to request, view, edit and cancel my time off (vacation, sick or personal leave), so that I can plan my absences without emailing HR.*

## Acceptance criteria

| ID | Criterion |
|---|---|
| AC-1 | I must be logged in, and I can only see and manage my own requests. |
| AC-2 | A request has a type (Vacation, Sick, Personal), a start date, an end date and an optional reason. New requests start as **Pending**. |
| AC-3 | The end date cannot be before the start date. |
| AC-4 | Vacation and Personal requests cannot start in the past. |
| AC-5 | A request cannot overlap with another of my active (Pending or Approved) requests. |
| AC-6 | Vacation requests cannot exceed my available balance (15 business days per year). |
| AC-7 | I can only edit or cancel a request while it is **Pending**. |
| AC-8 | I can list my requests and filter them by status. |

## Supporting story: account access

*As an employee, I want to create an account and log in, so that my leave requests are private to me.*

| ID | Criterion |
|---|---|
| AC-9 | I can register with my full name, email and password. The email must be unique. |
| AC-10 | I can log in with my email and password and receive an access token. Wrong credentials return a generic error. |
| AC-11 | Protected endpoints reject requests without a valid token (401). |

## Out of scope

- Manager approval workflow. Approved and Rejected requests exist only as seeded data.
- Public holidays in the business day calculation.
- Refresh tokens and password reset.