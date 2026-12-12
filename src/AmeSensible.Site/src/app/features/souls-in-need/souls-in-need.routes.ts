import { Routes } from '@angular/router';

export const SOULS_IN_NEED_ROUTES: Routes = [
  { path: '', title: 'souls.nearby.title', loadComponent: () => import('./nearby/souls-nearby').then((m) => m.SoulsNearby) },
  { path: 'report', title: 'souls.report.title', loadComponent: () => import('./report/report-soul').then((m) => m.ReportSoul) },
  { path: ':id', title: 'souls.no-description', loadComponent: () => import('./detail/soul-detail').then((m) => m.SoulDetail) },
];
