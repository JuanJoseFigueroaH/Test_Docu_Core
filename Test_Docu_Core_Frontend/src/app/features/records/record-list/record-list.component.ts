import { Component, inject, signal, type OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, type PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatFormFieldModule } from '@angular/material/form-field';
import { DatePipe } from '@angular/common';
import { PageTemplateComponent } from '../../../shared/templates/page-template/page-template.component';
import { RecordService } from '../../../core/services/record.service';
import { RecordTypeService } from '../../../core/services/record-type.service';
import { AuthService } from '../../../core/services/auth.service';
import { RecordSummaryDto, RecordTypeDto } from '../../../shared/models';

@Component({
  selector: 'app-record-list',
  standalone: true,
  imports: [
    RouterLink,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatPaginatorModule,
    MatSelectModule,
    MatFormFieldModule,
    DatePipe,
    PageTemplateComponent,
  ],
  templateUrl: './record-list.component.html',
  styleUrl: './record-list.component.scss',
})
export class RecordListComponent implements OnInit {
  private readonly recordService = inject(RecordService);
  private readonly recordTypeService = inject(RecordTypeService);
  private readonly auth = inject(AuthService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly items = signal<RecordSummaryDto[]>([]);
  readonly totalCount = signal(0);
  readonly recordTypes = signal<RecordTypeDto[]>([]);
  readonly filterType = signal('');
  readonly canCreate = signal(false);

  readonly displayedColumns = ['code', 'title', 'recordTypeName', 'status', 'createdAtUtc'];
  readonly pageSize = 20;
  private page = 1;

  ngOnInit(): void {
    this.canCreate.set(this.auth.hasRole('Admin', 'Editor'));
    this.recordTypeService.getAll().subscribe({
      next: (types) => this.recordTypes.set(types),
    });
    this.load();
  }

  onTypeFilter(typeId: string): void {
    this.filterType.set(typeId);
    this.page = 1;
    this.load();
  }

  onPage(event: PageEvent): void {
    this.page = event.pageIndex + 1;
    this.load();
  }

  private load(): void {
    this.loading.set(true);
    const typeId = this.filterType() || undefined;
    this.recordService.getAll(this.page, this.pageSize, typeId).subscribe({
      next: (result) => {
        this.items.set(result.items);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Error al cargar los expedientes.');
        this.loading.set(false);
      },
    });
  }
}
