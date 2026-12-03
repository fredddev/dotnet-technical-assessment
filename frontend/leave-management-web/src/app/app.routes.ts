import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Sign in',
    loadComponent: () => import('./features/auth/login/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    title: 'Create account',
    loadComponent: () => import('./features/auth/register/register-page').then((m) => m.RegisterPage),
  },
  {
    path: 'leave-requests',
    canActivate: [authGuard],
    children: [
      {
        path: '',
        title: 'My leave requests',
        loadComponent: () =>
          import('./features/leave-requests/list/leave-requests-page').then((m) => m.LeaveRequestsPage),
      },
      {
        path: 'new',
        title: 'New leave request',
        loadComponent: () =>
          import('./features/leave-requests/form/leave-request-form-page').then((m) => m.LeaveRequestFormPage),
      },
      {
        path: ':id/edit',
        title: 'Edit leave request',
        loadComponent: () =>
          import('./features/leave-requests/form/leave-request-form-page').then((m) => m.LeaveRequestFormPage),
      },
    ],
  },
  { path: '', pathMatch: 'full', redirectTo: 'leave-requests' },
  { path: '**', redirectTo: 'leave-requests' },
];
