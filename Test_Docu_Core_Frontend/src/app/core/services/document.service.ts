import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_CONFIG } from '../configuration/api.config';
import { DocumentDto } from '../../shared/models';

@Injectable({ providedIn: 'root' })
export class DocumentService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(API_CONFIG);
  private get url(): string {
    return `${this.config.baseUrl}/records`;
  }

  getAll(recordId: string): Observable<DocumentDto[]> {
    return this.http.get<DocumentDto[]>(`${this.url}/${recordId}/documents`);
  }

  getById(recordId: string, documentId: string): Observable<DocumentDto> {
    return this.http.get<DocumentDto>(`${this.url}/${recordId}/documents/${documentId}`);
  }

  upload(recordId: string, file: File, description?: string): Observable<DocumentDto> {
    const formData = new FormData();
    formData.append('file', file);
    if (description) {
      formData.append('description', description);
    }
    return this.http.post<DocumentDto>(`${this.url}/${recordId}/documents`, formData);
  }

  download(recordId: string, documentId: string): Observable<Blob> {
    return this.http.get(`${this.url}/${recordId}/documents/${documentId}/download`, {
      responseType: 'blob',
    });
  }
}
