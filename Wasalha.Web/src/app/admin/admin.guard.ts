import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { WasalhaApi } from '../api';

export const requireAdmin: CanActivateFn = async () => {
  const auth = inject(WasalhaApi);
  const router = inject(Router);
  return !!await auth.adminToken() || router.createUrlTree(['/login']);
};
