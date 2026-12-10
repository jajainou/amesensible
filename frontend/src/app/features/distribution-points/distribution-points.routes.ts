import { Routes } from '@angular/router';
import { authGuard, intermediaryGuard } from '../../core/auth/auth.guards';

export const DISTRIBUTION_POINTS_ROUTES: Routes = [
  { path: '', loadComponent: () => import('./nearby/points-nearby').then((m) => m.PointsNearby) },
  {
    path: 'new',
    canActivate: [authGuard, intermediaryGuard],
    loadComponent: () => import('./edit/point-edit').then((m) => m.PointEdit),
  },
  { path: ':id', loadComponent: () => import('./detail/point-detail').then((m) => m.PointDetail) },
  {
    path: ':id/edit',
    canActivate: [authGuard, intermediaryGuard],
    loadComponent: () => import('./edit/point-edit').then((m) => m.PointEdit),
  },
];
