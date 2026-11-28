import { Component, inject, signal, type OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { StatusBadgeComponent } from '../../shared/atoms/status-badge/status-badge.component';
import { PageTemplateComponent } from '../../shared/templates/page-template/page-template.component';
import { RecordTypeService } from '../../core/services/record-type.service';
import { RecordService } from '../../core/services/record.service';
import { RecordTypeDto } from '../../shared/models';
import { forkJoin } from 'rxjs';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [RouterLink, MatCardModule, MatIconModule, MatButtonModule, StatusBadgeComponent, PageTemplateComponent],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
})
export class DashboardComponent implements OnInit {
  private readonly recordTypeService = inject(RecordTypeService);
  private readonly recordService = inject(RecordService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly recordTypeCount = signal(0);
  readonly recordCount = signal(0);
  readonly recentTypes = signal<RecordTypeDto[]>([]);

  ngOnInit(): void {
    forkJoin({
      types: this.recordTypeService.getAll(),
      records: this.recordService.getAll(1, 1),
    }).subscribe({
      next: ({ types, records }) => {
        this.recordTypeCount.set(types.length);
        this.recordCount.set(records.totalCount);
        this.recentTypes.set(types.slice(0, 6));
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err.message ?? 'Error al cargar datos del dashboard.');
        this.loading.set(false);
      },
    });
  }

  getPublishedVersion(rt: RecordTypeDto): string {
    const published = rt.versions.find(v => v.status === 'Published');
    return published ? `v${published.versionNumber}` : 'Sin publicar';
  }
}
