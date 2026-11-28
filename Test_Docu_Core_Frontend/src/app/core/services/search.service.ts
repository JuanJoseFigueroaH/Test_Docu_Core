import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_CONFIG } from '../configuration/api.config';
import { SearchRecordsQuery, RecordSummaryDto, PagedResult } from '../../shared/models';

@Injectable({ providedIn: 'root' })
export class SearchService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(API_CONFIG);

  search(query: SearchRecordsQuery): Observable<PagedResult<RecordSummaryDto>> {
    return this.http.post<PagedResult<RecordSummaryDto>>(
      `${this.config.baseUrl}/records/search`,
      query,
    );
  }
}
