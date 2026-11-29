import { Component, inject, signal, computed, type OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTabsModule } from '@angular/material/tabs';
import { MatTableModule } from '@angular/material/table';
import { MatChipsModule } from '@angular/material/chips';
import { MatDialog } from '@angular/material/dialog';
import { MatExpansionModule } from '@angular/material/expansion';
import { DatePipe } from '@angular/common';
import { PageTemplateComponent } from '../../../shared/templates/page-template/page-template.component';
import { StatusBadgeComponent } from '../../../shared/atoms/status-badge/status-badge.component';
import { ConfirmDialogComponent } from '../../../shared/molecules/confirm-dialog/confirm-dialog.component';
import { RecordTypeService } from '../../../core/services/record-type.service';
import { RecordService } from '../../../core/services/record.service';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';
import {
  RecordTypeDto,
  RecordTypeVersionDto,
  VersionHistoryDto,
  RecordSummaryDto,
} from '../../../shared/models';

@Component({
  selector: 'app-record-type-detail',
  standalone: true,
  imports: [
    RouterLink,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatTabsModule,
    MatTableModule,
    MatChipsModule,
    MatExpansionModule,
    DatePipe,
    PageTemplateComponent,
    StatusBadgeComponent,
  ],
  templateUrl: './record-type-detail.component.html',
  styleUrl: './record-type-detail.component.scss',
})
export class RecordTypeDetailComponent implements OnInit {
  private readonly service = inject(RecordTypeService);
  private readonly recordService = inject(RecordService);
  private readonly route = inject(ActivatedRoute);
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly dialog = inject(MatDialog);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly recordType = signal<RecordTypeDto | null>(null);
  readonly history = signal<VersionHistoryDto[]>([]);
  readonly records = signal<RecordSummaryDto[]>([]);
  readonly selectedHistory = signal<VersionHistoryDto | null>(null);

  readonly publishedVersion = computed(() => {
    const rt = this.recordType();
    if (!rt) return null;
    return rt.versions
      .filter((v) => v.status === 'Published')
      .sort((a, b) => b.versionNumber - a.versionNumber)[0] ?? null;
  });

  readonly draftVersion = computed(() => {
    return this.recordType()?.versions.find((v) => v.status === 'Draft') ?? null;
  });

  readonly canEdit = signal(false);
  readonly canPublish = signal(false);

  readonly fieldColumns = ['displayOrder', 'fieldKey', 'label', 'dataType', 'isRequired', 'options'];
  readonly historyColumns = ['versionNumber', 'status', 'fieldCount', 'recordCount', 'changeDescription', 'publishedAtUtc'];
  readonly recordColumns = ['code', 'title', 'status', 'createdAtUtc'];

  ngOnInit(): void {
    this.canEdit.set(this.auth.hasRole('Admin', 'Editor'));
    this.canPublish.set(this.auth.hasRole('Admin'));
    const id = this.route.snapshot.paramMap.get('id')!;
    this.loadDetail(id);
    this.loadHistory(id);
    this.loadRecords(id);
  }

  publishVersion(version: RecordTypeVersionDto): void {
    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      data: {
        title: 'Publicar versión',
        message: `¿Está seguro de publicar la Versión ${version.versionNumber}? Esta acción no se puede deshacer.`,
        confirmText: 'Publicar',
      },
    });

    dialogRef.afterClosed().subscribe((confirmed) => {
      if (confirmed) {
        const rtId = this.recordType()!.id;
        this.service.publishVersion(rtId, version.versionNumber).subscribe({
          next: () => {
            this.notifications.success(`versión ${version.versionNumber} publicada exitosamente.`);
            this.loadDetail(rtId);
            this.loadHistory(rtId);
          },
          error: () => {
            this.notifications.error('Error al publicar la Versión.');
          },
        });
      }
    });
  }

  private loadDetail(id: string): void {
    this.service.getById(id).subscribe({
      next: (rt) => {
        this.recordType.set(rt);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Error al cargar el tipo de expediente.');
        this.loading.set(false);
      },
    });
  }

  private loadHistory(id: string): void {
    this.service.getHistory(id).subscribe({
      next: (h) => this.history.set(h),
    });
  }

  private loadRecords(id: string): void {
    this.recordService.getAll(1, 50, id).subscribe({
      next: (r) => this.records.set(r.items),
    });
  }
}
