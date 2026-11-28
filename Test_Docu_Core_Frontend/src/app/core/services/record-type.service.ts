import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_CONFIG } from '../configuration/api.config';
import {
  RecordTypeDto,
  RecordTypeVersionDto,
  CreateRecordTypeRequest,
  CreateRecordTypeVersionRequest,
  CreateFieldDefinitionRequest,
  VersionHistoryDto,
  VersionPreviewDto,
  PublishVersionResultDto,
} from '../../shared/models';

@Injectable({ providedIn: 'root' })
export class RecordTypeService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(API_CONFIG);
  private get url(): string {
    return `${this.config.baseUrl}/record-types`;
  }

  getAll(): Observable<RecordTypeDto[]> {
    return this.http.get<RecordTypeDto[]>(this.url);
  }

  getById(id: string): Observable<RecordTypeDto> {
    return this.http.get<RecordTypeDto>(`${this.url}/${id}`);
  }

  create(request: CreateRecordTypeRequest): Observable<RecordTypeDto> {
    return this.http.post<RecordTypeDto>(this.url, request);
  }

  getVersions(recordTypeId: string): Observable<RecordTypeVersionDto[]> {
    return this.http.get<RecordTypeVersionDto[]>(`${this.url}/${recordTypeId}/versions`);
  }

  getVersion(recordTypeId: string, versionNumber: number): Observable<RecordTypeVersionDto> {
    return this.http.get<RecordTypeVersionDto>(
      `${this.url}/${recordTypeId}/versions/${versionNumber}`,
    );
  }

  createVersion(recordTypeId: string, request: CreateRecordTypeVersionRequest): Observable<RecordTypeVersionDto> {
    return this.http.post<RecordTypeVersionDto>(
      `${this.url}/${recordTypeId}/versions`,
      request,
    );
  }

  evolve(recordTypeId: string, fields: CreateFieldDefinitionRequest[]): Observable<RecordTypeDto> {
    return this.http.post<RecordTypeDto>(
      `${this.url}/${recordTypeId}/evolve`,
      { fields },
    );
  }

  previewChanges(recordTypeId: string): Observable<VersionPreviewDto> {
    return this.http.post<VersionPreviewDto>(
      `${this.url}/${recordTypeId}/versions/preview`,
      {},
    );
  }

  publishVersion(recordTypeId: string, versionNumber: number): Observable<PublishVersionResultDto> {
    return this.http.post<PublishVersionResultDto>(
      `${this.url}/${recordTypeId}/versions/${versionNumber}/publish`,
      {},
    );
  }

  getHistory(recordTypeId: string): Observable<VersionHistoryDto[]> {
    return this.http.get<VersionHistoryDto[]>(`${this.url}/${recordTypeId}/versions/history`);
  }
}
