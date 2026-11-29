import { Component, inject, signal, computed, type OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, type PageEvent } from '@angular/material/paginator';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatTooltipModule } from '@angular/material/tooltip';
import { DatePipe } from '@angular/common';
import { PageTemplateComponent } from '../../../shared/templates/page-template/page-template.component';
import { StatusBadgeComponent } from '../../../shared/atoms/status-badge/status-badge.component';
import { RecordTypeService } from '../../../core/services/record-type.service';
import { AuthService } from '../../../core/services/auth.service';
import { RecordTypeDto } from '../../../shared/models';

@Component({
  selector: 'app-record-type-list',
  standalone: true,
  imports: [
    RouterLink,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatPaginatorModule,
    MatFormFieldModule,
    MatInputModule,
    MatTooltipModule,
    DatePipe,
    PageTemplateComponent,
    StatusBadgeComponent,
  ],
  templateUrl: './record-type-list.component.html',
  styleUrl: './record-type-list.component.scss',
})
export class RecordTypeListComponent implements OnInit {
  private readonly service = inject(RecordTypeService);
  private readonly auth = inject(AuthService);

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly allItems = signal<RecordTypeDto[]>([]);
  readonly searchTerm = signal('');
  readonly pageIndex = signal(0);
  readonly canCreate = signal(false);

  readonly filteredItems = computed(() => {
    const term = this.searchTerm().toLowerCase();
    if (!term) return this.allItems();
    return this.allItems().filter(
      (rt) => rt.name.toLowerCase().includes(term) || rt.prefix.toLowerCase().includes(term),
    );
  });

  readonly paginatedItems = computed(() => {
    const start = this.pageIndex() * this.pageSize;
    return this.filteredItems().slice(start, start + this.pageSize);
  });

  readonly displayedColumns = ['name', 'prefix', 'currentVersion', 'status', 'createdAt', 'actions'];
  readonly pageSize = 25;

  ngOnInit(): void {
    this.canCreate.set(this.auth.hasRole('Admin', 'Editor'));
    this.load();
  }

  onSearch(event: Event): void {
    this.searchTerm.set((event.target as HTMLInputElement).value);
    this.pageIndex.set(0);
  }

  onPage(event: PageEvent): void {
    this.pageIndex.set(event.pageIndex);
  }

  getPublishedVersion(rt: RecordTypeDto): string {
    const published = rt.versions?.find((v) => v.status === 'Published');
    return published ? `v${published.versionNumber}` : 'â€”';
  }

  private load(): void {
    this.loading.set(true);
    this.service.getAll().subscribe({
      next: (types) => {
        this.allItems.set(types);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Error al cargar los tipos de expediente.');
        this.loading.set(false);
      },
    });
  }
}
