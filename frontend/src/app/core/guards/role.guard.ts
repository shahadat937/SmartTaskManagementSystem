import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

// Usage: canActivate: [authGuard, roleGuard(['Admin', 'ProjectManager'])]
export const roleGuard = (allowedRoles: string[]): CanActivateFn => () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (authService.hasRole(allowedRoles)) return true;

  router.navigate(['/dashboard']);
  return false;
};
