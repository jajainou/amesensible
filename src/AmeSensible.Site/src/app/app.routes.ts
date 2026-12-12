import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/auth/auth.guards';

export const routes: Routes = [
  {
    path: '',
    title: 'home.title',
    loadComponent: () => import('./features/home/home').then((m) => m.Home),
  },
  {
    path: 'souls-in-need',
    canActivate: [authGuard],
    loadChildren: () => import('./features/souls-in-need/souls-in-need.routes').then((m) => m.SOULS_IN_NEED_ROUTES),
  },
  {
    path: 'offers',
    canActivate: [authGuard],
    loadChildren: () => import('./features/offers/offers.routes').then((m) => m.OFFERS_ROUTES),
  },
  {
    // Public: a Soul In Need has no account.
    path: 'distribution-points',
    loadChildren: () =>
      import('./features/distribution-points/distribution-points.routes').then((m) => m.DISTRIBUTION_POINTS_ROUTES),
  },
  {
    path: 'my-activity',
    title: 'activity.title',
    canActivate: [authGuard],
    loadComponent: () => import('./features/my-activity/my-activity').then((m) => m.MyActivity),
  },
  {
    path: 'intermediary',
    title: 'home.intermediary-link',
    canActivate: [authGuard],
    loadComponent: () => import('./features/intermediary/intermediary-apply').then((m) => m.IntermediaryApply),
  },
  {
    path: 'admin/applications',
    title: 'admin.title',
    canActivate: [authGuard, adminGuard],
    loadComponent: () => import('./features/admin/applications-review').then((m) => m.ApplicationsReview),
  },
  {
    path: 'admin/intermediaries',
    title: 'admin.intermediaries.title',
    canActivate: [authGuard, adminGuard],
    loadComponent: () => import('./features/admin/intermediaries').then((m) => m.Intermediaries),
  },
  {
    path: 'admin/abuse-reports',
    title: 'admin.reports.title',
    canActivate: [authGuard, adminGuard],
    loadComponent: () => import('./features/admin/abuse-reports').then((m) => m.AbuseReports),
  },
  { path: '**', redirectTo: '' },
];

