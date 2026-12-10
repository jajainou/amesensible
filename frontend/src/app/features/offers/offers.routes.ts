import { Routes } from '@angular/router';

export const OFFERS_ROUTES: Routes = [
  { path: '', loadComponent: () => import('./nearby/offers-nearby').then((m) => m.OffersNearby) },
  { path: 'new', loadComponent: () => import('./publish/publish-offer').then((m) => m.PublishOffer) },
  { path: ':id', loadComponent: () => import('./detail/offer-detail').then((m) => m.OfferDetail) },
];
