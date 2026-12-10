import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { toParams } from './http-params';
import { HelpCategory, NearbySearch, Offer, ReportSoulInNeed, ReportSoulInNeedResult, SoulInNeed } from './models';

@Injectable({ providedIn: 'root' })
export class SoulsInNeedApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/souls-in-need';

  nearby(search: NearbySearch): Observable<SoulInNeed[]> {
    return this.http.get<SoulInNeed[]>(`${this.base}/nearby`, { params: toParams(search) });
  }

  mine(): Observable<SoulInNeed[]> {
    return this.http.get<SoulInNeed[]>(`${this.base}/mine`);
  }

  get(id: number): Observable<SoulInNeed> {
    return this.http.get<SoulInNeed>(`${this.base}/${id}`);
  }

  report(report: ReportSoulInNeed): Observable<ReportSoulInNeedResult> {
    return this.http.post<ReportSoulInNeedResult>(this.base, report);
  }

  confirmPresence(id: number): Observable<SoulInNeed> {
    return this.http.post<SoulInNeed>(`${this.base}/${id}/confirm-presence`, {});
  }

  close(id: number): Observable<SoulInNeed> {
    return this.http.post<SoulInNeed>(`${this.base}/${id}/close`, {});
  }

  addNeed(id: number, category: HelpCategory, description: string | null): Observable<SoulInNeed> {
    return this.http.post<SoulInNeed>(`${this.base}/${id}/needs`, { category, description });
  }

  needAction(id: number, needId: number, action: 'take-charge' | 'release' | 'fulfil' | 'cancel'): Observable<SoulInNeed> {
    return this.http.post<SoulInNeed>(`${this.base}/${id}/needs/${needId}/${action}`, {});
  }

  matchingOffers(id: number, needId: number, distanceInMeters: number): Observable<Offer[]> {
    return this.http.get<Offer[]>(`${this.base}/${id}/needs/${needId}/matching-offers`, {
      params: toParams({ distanceInMeters }),
    });
  }
}
