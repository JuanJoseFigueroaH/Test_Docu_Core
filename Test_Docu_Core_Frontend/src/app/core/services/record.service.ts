import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_CONFIG } from '../configuration/api.config';
import { RecordDto, RecordSummaryDto, CreateRecordRequest, PagedResult } from '../../shared/models';

@Injectable({ providedIn: 'root' })
export class RecordService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(API_CONFIG);
  private get url(): string {
    return `${this.config.baseUrl}/records`;
  }

  getAll(
    page = 1,
    pageSize = 20,
    recordTypeId?: string,
    status?: string,
  ): Observable<PagedResult<RecordSummaryDto>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (recordTypeId) params = params.set('recordTypeId', recordTypeId);
    if (status) params = params.set('status', status);
    return this.http.get<PagedResult<RecordSummaryDto>>(this.url, { params });
  }

  getById(id: string): Observable<RecordDto> {
    return this.http.get<RecordDto>(`${this.url}/${id}`);
  }

  getByCode(code: string): Observable<RecordDto> {
    return this.http.get<RecordDto>(`${this.url}/by-code/${code}`);
  }

  create(request: CreateRecordRequest, idempotencyKey?: string): Observable<RecordDto> {
    const headers: Record<string, string> = {};
    if (idempotencyKey) {
      headers['Idempotency-Key'] = idempotencyKey;
    }
    return this.http.post<RecordDto>(this.url, request, { headers });
  }
}
