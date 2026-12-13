import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { toParams } from './http-params';
import { NearbySearch, Offer, OfferLossReason, PublishOffer, SoulInNeed } from './models';

export type OfferAction = 'reserve' | 'cancel-reservation' | 'withdraw';

@Injectable({ providedIn: 'root' })
export class OffersApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/offers';

  nearby(search: NearbySearch): Observable<Offer[]> {
    return this.http.get<Offer[]>(`${this.base}/nearby`, { params: toParams(search) });
  }

  mine(): Observable<Offer[]> {
    return this.http.get<Offer[]>(`${this.base}/mine`);
  }

  get(id: number): Observable<Offer> {
    return this.http.get<Offer>(`${this.base}/${id}`);
  }

  publish(offer: PublishOffer): Observable<Offer> {
    return this.http.post<Offer>(this.base, offer);
  }

  act(id: number, action: OfferAction): Observable<Offer> {
    return this.http.post<Offer>(`${this.base}/${id}/${action}`, {});
  }

  /** With the code given by the intermediary. */
  handOver(id: number, code: string): Observable<Offer> {
    return this.http.post<Offer>(`${this.base}/${id}/hand-over`, { code });
  }

  republish(id: number, latitude: number, longitude: number): Observable<Offer> {
    return this.http.post<Offer>(`${this.base}/${id}/republish`, { latitude, longitude });
  }

  distribute(id: number, soulInNeedId: number, needId: number): Observable<Offer> {
    return this.http.post<Offer>(`${this.base}/${id}/distribute`, { soulInNeedId, needId });
  }

  distributeAtPoint(id: number, distributionPointId: number): Observable<Offer> {
    return this.http.post<Offer>(`${this.base}/${id}/distribute-at-point`, { distributionPointId });
  }

  declareLost(id: number, reason: OfferLossReason, note: string | null): Observable<Offer> {
    return this.http.post<Offer>(`${this.base}/${id}/declare-lost`, { reason, note });
  }

  matchingNeeds(id: number, search: Omit<NearbySearch, 'category'>): Observable<SoulInNeed[]> {
    return this.http.get<SoulInNeed[]>(`${this.base}/${id}/matching-needs`, { params: toParams(search) });
  }
}
