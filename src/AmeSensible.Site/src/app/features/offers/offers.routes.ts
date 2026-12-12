import { Routes } from '@angular/router';

export const OFFERS_ROUTES: Routes = [
  { path: '', title: 'offers.nearby.title', loadComponent: () => import('./nearby/offers-nearby').then((m) => m.OffersNearby) },
  { path: 'new', title: 'offers.publish.title', loadComponent: () => import('./publish/publish-offer').then((m) => m.PublishOffer) },
  { path: ':id', title: 'nav.give', loadComponent: () => import('./detail/offer-detail').then((m) => m.OfferDetail) },
];
