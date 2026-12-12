import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { toParams } from './http-params';
import { AbuseReport, AbuseReportStatus, ReportAbuse } from './models';

@Injectable({ providedIn: 'root' })
export class AbuseReportsApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/abuse-reports';

  report(report: ReportAbuse): Observable<void> {
    return this.http.post<void>(this.base, report);
  }

  list(status: AbuseReportStatus): Observable<AbuseReport[]> {
    return this.http.get<AbuseReport[]>(this.base, { params: toParams({ status }) });
  }

  review(id: number, upheld: boolean, note: string | null): Observable<AbuseReport> {
    return this.http.post<AbuseReport>(`${this.base}/${id}/review`, { upheld, note });
  }
}
