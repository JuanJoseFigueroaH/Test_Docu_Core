import { Component, inject, signal, type OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTabsModule } from '@angular/material/tabs';
import { MatTableModule } from '@angular/material/table';
import { MatDividerModule } from '@angular/material/divider';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { DatePipe } from '@angular/common';
import { PageTemplateComponent } from '../../../shared/templates/page-template/page-template.component';
import { StatusBadgeComponent } from '../../../shared/atoms/status-badge/status-badge.component';
import { FileSizePipe } from '../../../shared/pipes/file-size.pipe';
import { RecordService } from '../../../core/services/record.service';
import { DocumentService } from '../../../core/services/document.service';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';
import { RecordDto, DocumentDto } from '../../../shared/models';

const MAX_PDF_SIZE = 20 * 1024 * 1024; // 20 MiB

@Component({
  selector: 'app-record-detail',
  standalone: true,
  imports: [
    RouterLink,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatTabsModule,
    MatTableModule,
    MatDividerModule,
    MatProgressBarModule,
    MatTooltipModule,
    DatePipe,
    PageTemplateComponent,
    StatusBadgeComponent,
    FileSizePipe,
  ],
  templateUrl: './record-detail.component.html',
  styleUrl: './record-detail.component.scss',
})
export class RecordDetailComponent implements OnInit {
  private readonly recordService = inject(RecordService);
  private readonly documentService = inject(DocumentService);
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly route = inject(ActivatedRoute);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly record = signal<RecordDto | null>(null);
  readonly documents = signal<DocumentDto[]>([]);
  readonly uploading = signal(false);
  readonly uploadError = signal<string | null>(null);
  readonly canUpload = signal(false);
  readonly dragOver = signal(false);

  readonly docColumns = ['fileName', 'fileSizeBytes', 'status', 'createdAtUtc', 'actions'];

  ngOnInit(): void {
    this.canUpload.set(this.auth.hasRole('Admin', 'Editor'));
    const id = this.route.snapshot.paramMap.get('id')!;
    this.recordService.getById(id).subscribe({
      next: (r) => {
        this.record.set(r);
        this.documents.set(r.documents ?? []);
        this.loading.set(false);
        this.loadDocuments(r.id);
      },
      error: () => {
        this.error.set('Error al cargar el expediente.');
        this.loading.set(false);
      },
    });
  }

  displayValue(fv: RecordDto['fieldValues'][0]): string {
    if (fv.optionValue) return fv.optionValue;
    if (fv.textValue != null) return fv.textValue;
    if (fv.numberValue != null) return String(fv.numberValue);
    if (fv.dateValue != null) return new Date(fv.dateValue).toLocaleDateString();
    return 'â€”';
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.dragOver.set(true);
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.dragOver.set(false);
    const file = event.dataTransfer?.files[0];
    if (file) this.uploadFile(file);
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (file) this.uploadFile(file);
    input.value = '';
  }

  downloadDoc(recordId: string, documentId: string, fileName: string): void {
    this.documentService.download(recordId, documentId).subscribe({
      next: (blob) => {
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = fileName;
        a.click();
        window.URL.revokeObjectURL(url);
      },
      error: () => {
        this.notifications.error('Error al descargar el documento.');
      },
    });
  }

  private uploadFile(file: File): void {
    this.uploadError.set(null);

    if (!file.name.toLowerCase().endsWith('.pdf')) {
      this.uploadError.set('Solo se permiten archivos PDF.');
      return;
    }
    if (file.size > MAX_PDF_SIZE) {
      this.uploadError.set(`El archivo excede el Tamaño máximo de 20 MiB (${(file.size / 1024 / 1024).toFixed(1)} MiB).`);
      return;
    }

    const record = this.record();
    if (!record) return;

    this.uploading.set(true);
    this.documentService.upload(record.id, file).subscribe({
      next: () => {
        this.uploading.set(false);
        this.notifications.success('Documento subido exitosamente.');
        this.loadDocuments(record.id);
      },
      error: (err) => {
        this.uploading.set(false);
        const detail = err.error?.detail || err.error?.title || 'Error al subir el documento.';
        this.uploadError.set(detail);
      },
    });
  }

  private loadDocuments(recordId: string): void {
    this.documentService.getAll(recordId).subscribe({
      next: (docs) => this.documents.set(docs),
    });
  }
}
