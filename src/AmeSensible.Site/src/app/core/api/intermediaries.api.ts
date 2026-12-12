import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { toParams } from './http-params';
import {
  IntermediaryApplication,
  IntermediaryApplicationStatus,
  IntermediaryKind,
  IntermediaryOverview,
  IntermediaryStanding,
} from './models';

@Injectable({ providedIn: 'root' })
export class IntermediariesApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/intermediary-applications';
  private readonly standings = '/api/intermediaries';

  mine(): Observable<IntermediaryApplication[]> {
    return this.http.get<IntermediaryApplication[]>(`${this.base}/mine`);
  }

  submit(
    kind: IntermediaryKind,
    organizationName: string,
    registrationNumber: string | null,
    motivation: string,
    charterAccepted: boolean,
  ): Observable<IntermediaryApplication> {
    return this.http.post<IntermediaryApplication>(this.base, {
      kind,
      organizationName,
      registrationNumber,
      motivation,
      charterAccepted,
    });
  }

  list(status: IntermediaryApplicationStatus): Observable<IntermediaryApplication[]> {
    return this.http.get<IntermediaryApplication[]>(this.base, { params: toParams({ status }) });
  }

  approve(id: number, note: string | null): Observable<IntermediaryApplication> {
    return this.http.post<IntermediaryApplication>(`${this.base}/${id}/approve`, { note });
  }

  reject(id: number, note: string): Observable<IntermediaryApplication> {
    return this.http.post<IntermediaryApplication>(`${this.base}/${id}/reject`, { note });
  }

  myStanding(): Observable<IntermediaryStanding> {
    return this.http.get<IntermediaryStanding>(`${this.standings}/me`);
  }

  acceptCharter(): Observable<IntermediaryStanding> {
    return this.http.post<IntermediaryStanding>(`${this.standings}/me/accept-charter`, {});
  }

  all(): Observable<IntermediaryOverview[]> {
    return this.http.get<IntermediaryOverview[]>(this.standings);
  }

  suspend(userId: string, reason: string): Observable<IntermediaryStanding> {
    return this.http.post<IntermediaryStanding>(`${this.standings}/${encodeURIComponent(userId)}/suspend`, { reason });
  }

  reinstate(userId: string): Observable<IntermediaryStanding> {
    return this.http.post<IntermediaryStanding>(`${this.standings}/${encodeURIComponent(userId)}/reinstate`, {});
  }

  /** Null: back to the progressive allowance. */
  setAllowance(userId: string, allowance: number | null): Observable<IntermediaryStanding> {
    return this.http.put<IntermediaryStanding>(`${this.standings}/${encodeURIComponent(userId)}/allowance`, { allowance });
  }
}
