import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ImpactStats } from './models';

@Injectable({ providedIn: 'root' })
export class StatsApi {
  private readonly http = inject(HttpClient);

  get(): Observable<ImpactStats> {
    return this.http.get<ImpactStats>('/api/stats');
  }
}
