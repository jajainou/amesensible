import { Routes } from '@angular/router';

export const SOULS_IN_NEED_ROUTES: Routes = [
  { path: '', loadComponent: () => import('./nearby/souls-nearby').then((m) => m.SoulsNearby) },
  { path: 'report', loadComponent: () => import('./report/report-soul').then((m) => m.ReportSoul) },
  { path: ':id', loadComponent: () => import('./detail/soul-detail').then((m) => m.SoulDetail) },
];
