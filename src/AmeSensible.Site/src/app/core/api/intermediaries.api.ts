import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { toParams } from './http-params';
import { IntermediaryApplication, IntermediaryApplicationStatus, IntermediaryKind } from './models';

@Injectable({ providedIn: 'root' })
export class IntermediariesApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/intermediary-applications';

  mine(): Observable<IntermediaryApplication[]> {
    return this.http.get<IntermediaryApplication[]>(`${this.base}/mine`);
  }

  submit(kind: IntermediaryKind, organizationName: string, motivation: string): Observable<IntermediaryApplication> {
    return this.http.post<IntermediaryApplication>(this.base, { kind, organizationName, motivation });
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
}
