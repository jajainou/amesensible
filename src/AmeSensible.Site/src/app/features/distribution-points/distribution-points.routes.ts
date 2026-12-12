import { Routes } from '@angular/router';
import { authGuard, intermediaryGuard } from '../../core/auth/auth.guards';

export const DISTRIBUTION_POINTS_ROUTES: Routes = [
  {
    path: '',
    title: 'seo.points-title',
    data: { description: 'seo.points' },
    loadComponent: () => import('./nearby/points-nearby').then((m) => m.PointsNearby),
  },
  {
    path: 'new',
    title: 'points.declare',
    canActivate: [authGuard, intermediaryGuard],
    loadComponent: () => import('./edit/point-edit').then((m) => m.PointEdit),
  },
  {
    path: ':id',
    title: 'nav.points',
    data: { description: 'seo.points' },
    loadComponent: () => import('./detail/point-detail').then((m) => m.PointDetail),
  },
  {
    path: ':id/edit',
    title: 'points.edit-title',
    canActivate: [authGuard, intermediaryGuard],
    loadComponent: () => import('./edit/point-edit').then((m) => m.PointEdit),
  },
];
