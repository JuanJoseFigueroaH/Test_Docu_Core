import { Component, inject, signal, type OnInit } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, FormArray, FormGroup, Validators } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatPaginatorModule, type PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatChipsModule } from '@angular/material/chips';
import { RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { SearchService } from '../../core/services/search.service';
import { RecordTypeService } from '../../core/services/record-type.service';
import { StatusBadgeComponent } from '../../shared/atoms/status-badge/status-badge.component';
import {
  RecordTypeDto,
  RecordTypeVersionDto,
  FieldDefinitionDto,
  RecordSummaryDto,
  PagedResult,
  SearchOperator,
} from '../../shared/models';

@Component({
  selector: 'app-search',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
    MatTableModule,
    MatPaginatorModule,
    MatProgressBarModule,
    MatChipsModule,
    DatePipe,
    StatusBadgeComponent,
  ],
  templateUrl: './search.component.html',
  styleUrl: './search.component.scss',
})
export class SearchComponent implements OnInit {
  private readonly searchService = inject(SearchService);
  private readonly recordTypeService = inject(RecordTypeService);
  private readonly fb = inject(FormBuilder);

  readonly recordTypes = signal<RecordTypeDto[]>([]);
  readonly availableFields = signal<FieldDefinitionDto[]>([]);
  readonly searching = signal(false);
  readonly result = signal<PagedResult<RecordSummaryDto> | null>(null);
  readonly clientElapsedMs = signal<number | null>(null);

  readonly pageSize = 20;
  readonly resultColumns = ['code', 'title', 'recordTypeName', 'status', 'createdAtUtc'];

  readonly operators: { value: SearchOperator; label: string }[] = [
    { value: 'eq', label: 'Igual' },
    { value: 'ne', label: 'Diferente' },
    { value: 'gt', label: 'Mayor que' },
    { value: 'gte', label: 'Mayor o igual' },
    { value: 'lt', label: 'Menor que' },
    { value: 'lte', label: 'Menor o igual' },
    { value: 'contains', label: 'Contiene' },
  ];

  readonly searchForm = this.fb.group({
    filters: this.fb.array<FormGroup>([]),
    sortField: [''],
    sortDirection: ['asc' as 'asc' | 'desc'],
  });

  private selectedTypeId = '';
  private page = 1;

  get filtersArray(): FormArray<FormGroup> {
    return this.searchForm.controls.filters;
  }

  ngOnInit(): void {
    this.recordTypeService.getAll().subscribe({
      next: (types) => this.recordTypes.set(types),
    });
  }

  onTypeSelected(typeId: string): void {
    this.selectedTypeId = typeId;
    this.result.set(null);
    this.filtersArray.clear();
    this.recordTypeService.getById(typeId).subscribe({
      next: (detail) => {
        const published = detail.versions
          .filter((v: RecordTypeVersionDto) => v.status === 'Published')
          .sort((a: RecordTypeVersionDto, b: RecordTypeVersionDto) => b.versionNumber - a.versionNumber);
        const version = published[0];
        this.availableFields.set(
          version ? [...version.fieldDefinitions].sort((a, b) => a.displayOrder - b.displayOrder) : [],
        );
      },
    });
  }

  addFilter(): void {
    this.filtersArray.push(
      this.fb.group({
        fieldKey: ['', Validators.required],
        operator: ['eq' as SearchOperator, Validators.required],
        value: ['', Validators.required],
      }),
    );
  }

  removeFilter(index: number): void {
    this.filtersArray.removeAt(index);
  }

  doSearch(): void {
    if (!this.selectedTypeId) return;
    this.page = 1;
    this.executeSearch();
  }

  onPage(event: PageEvent): void {
    this.page = event.pageIndex + 1;
    this.executeSearch();
  }

  private executeSearch(): void {
    this.searching.set(true);
    const raw = this.searchForm.getRawValue();
    const start = performance.now();

    const filters = raw.filters.map((f) => ({
      fieldKey: f['fieldKey'] as string,
      operator: f['operator'] as string,
      value: f['value'] as unknown,
    }));

    const sort = raw.sortField
      ? { fieldKey: raw.sortField, direction: raw.sortDirection ?? 'asc' }
      : undefined;

    this.searchService
      .search({
        recordTypeId: this.selectedTypeId,
        filters: filters.length > 0 ? filters : undefined,
        sort,
        page: this.page,
        pageSize: this.pageSize,
      })
      .subscribe({
        next: (res) => {
          this.clientElapsedMs.set(Math.round(performance.now() - start));
          this.result.set(res);
          this.searching.set(false);
        },
        error: () => {
          this.searching.set(false);
        },
      });
  }
}
