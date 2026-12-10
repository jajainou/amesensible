import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { toParams } from './http-params';
import { DistributionPoint, DistributionPointInput, NearbySearch } from './models';

@Injectable({ providedIn: 'root' })
export class DistributionPointsApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/distribution-points';

  nearby(search: NearbySearch): Observable<DistributionPoint[]> {
    return this.http.get<DistributionPoint[]>(`${this.base}/nearby`, { params: toParams(search) });
  }

  mine(): Observable<DistributionPoint[]> {
    return this.http.get<DistributionPoint[]>(`${this.base}/mine`);
  }

  get(id: number): Observable<DistributionPoint> {
    return this.http.get<DistributionPoint>(`${this.base}/${id}`);
  }

  create(point: DistributionPointInput): Observable<DistributionPoint> {
    return this.http.post<DistributionPoint>(this.base, point);
  }

  update(id: number, point: DistributionPointInput): Observable<DistributionPoint> {
    return this.http.put<DistributionPoint>(`${this.base}/${id}`, point);
  }

  setActive(id: number, active: boolean): Observable<DistributionPoint> {
    return this.http.post<DistributionPoint>(`${this.base}/${id}/${active ? 'activate' : 'deactivate'}`, {});
  }
}
