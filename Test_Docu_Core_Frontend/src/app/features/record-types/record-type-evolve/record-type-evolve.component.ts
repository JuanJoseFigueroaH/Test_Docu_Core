import { Component, inject, signal, type OnInit } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  ReactiveFormsModule,
  FormBuilder,
  FormArray,
  FormGroup,
  Validators,
} from '@angular/forms';
import { CdkDragDrop, DragDropModule, moveItemInArray } from '@angular/cdk/drag-drop';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDividerModule } from '@angular/material/divider';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatChipsModule } from '@angular/material/chips';
import { MatDialog } from '@angular/material/dialog';
import { PageTemplateComponent } from '../../../shared/templates/page-template/page-template.component';
import { ConfirmDialogComponent } from '../../../shared/molecules/confirm-dialog/confirm-dialog.component';
import { RecordTypeService } from '../../../core/services/record-type.service';
import { NotificationService } from '../../../core/services/notification.service';
import { HasUnsavedChanges } from '../../../core/guards/unsaved-changes.guard';
import type {
  RecordTypeDto,
  FieldType,
  VersionPreviewDto,
} from '../../../shared/models';

@Component({
  selector: 'app-record-type-evolve',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    DragDropModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatCheckboxModule,
    MatButtonModule,
    MatIconModule,
    MatDividerModule,
    MatProgressBarModule,
    MatTooltipModule,
    MatChipsModule,
    RouterLink,
    PageTemplateComponent,
  ],
  templateUrl: './record-type-evolve.component.html',
  styleUrl: './record-type-evolve.component.scss',
})
export class RecordTypeEvolveComponent implements OnInit, HasUnsavedChanges {
  private readonly service = inject(RecordTypeService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);
  private readonly dialog = inject(MatDialog);
  private readonly fb = inject(FormBuilder);

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly recordType = signal<RecordTypeDto | null>(null);
  readonly preview = signal<VersionPreviewDto | null>(null);
  readonly step = signal<'edit' | 'preview'>('edit');
  readonly fieldTypes: FieldType[] = ['Text', 'Number', 'Date', 'Boolean', 'List'];
  private draftVersionNumber: number | null = null;

  readonly form = this.fb.nonNullable.group({
    changeDescription: [''],
    fields: this.fb.array<FormGroup>([]),
  });

  get fieldsArray(): FormArray<FormGroup> {
    return this.form.controls.fields;
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty && !this.saving();
  }

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.service.getById(id).subscribe({
      next: (rt) => {
        this.recordType.set(rt);
        this.populateFromPublished(rt);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Error al cargar el tipo de expediente.');
        this.loading.set(false);
      },
    });
  }

  addField(): void {
    this.fieldsArray.push(this.fb.group({
      fieldKey: ['', [Validators.required, Validators.pattern(/^[a-z][a-z0-9_]*$/)]],
      name: ['', Validators.required],
      label: ['', Validators.required],
      dataType: ['Text' as FieldType, Validators.required],
      isRequired: [false],
      options: this.fb.array<FormGroup>([]),
      _removed: [false],
    }));
    this.form.markAsDirty();
  }

  removeField(index: number): void {
    this.fieldsArray.removeAt(index);
    this.form.markAsDirty();
  }

  dropField(event: CdkDragDrop<FormGroup[]>): void {
    moveItemInArray(this.fieldsArray.controls, event.previousIndex, event.currentIndex);
    this.form.markAsDirty();
  }

  addOption(fieldIndex: number): void {
    this.getOptionsArray(fieldIndex).push(this.fb.group({ value: ['', Validators.required] }));
  }

  removeOption(fieldIndex: number, optionIndex: number): void {
    this.getOptionsArray(fieldIndex).removeAt(optionIndex);
  }

  getOptionsArray(fieldIndex: number): FormArray<FormGroup> {
    return this.fieldsArray.at(fieldIndex).get('options') as FormArray<FormGroup>;
  }

  createDraftAndPreview(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    const rtId = this.recordType()!.id;
    const raw = this.form.getRawValue();

    const fields = raw.fields.map((f, i) => ({
      fieldKey: f['fieldKey'] as string,
      name: f['name'] as string,
      label: (f['label'] || f['name']) as string,
      dataType: f['dataType'] as string,
      isRequired: f['isRequired'] as boolean,
      displayOrder: i + 1,
      defaultValue: null,
      validationPattern: null,
      options: f['dataType'] === 'List'
        ? (f['options'] as { value: string }[]).map((o, oi) => ({ value: o.value, displayOrder: oi + 1 }))
        : [],
    }));

    this.service.createVersion(rtId, {
      fields,
      changeDescription: raw.changeDescription || null,
    }).subscribe({
      next: (version) => {
        this.draftVersionNumber = version.versionNumber;
        this.service.previewChanges(rtId).subscribe({
          next: (prev) => {
            this.preview.set(prev);
            this.step.set('preview');
            this.saving.set(false);
          },
          error: () => {
            this.notifications.error('Error al generar la vista previa.');
            this.saving.set(false);
          },
        });
      },
      error: () => {
        this.notifications.error('Error al crear el borrador.');
        this.saving.set(false);
      },
    });
  }

  confirmPublish(): void {
    if (!this.draftVersionNumber) return;

    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      data: {
        title: 'Confirmar Publicación',
        message: `¿Está seguro de publicar la Versión ${this.draftVersionNumber}? Los expedientes existentes conservarán su Versión original.`,
        confirmText: 'Publicar',
      },
    });

    dialogRef.afterClosed().subscribe((confirmed) => {
      if (confirmed) {
        this.saving.set(true);
        const rtId = this.recordType()!.id;
        this.service.publishVersion(rtId, this.draftVersionNumber!).subscribe({
          next: () => {
            this.notifications.success(`versión ${this.draftVersionNumber} publicada exitosamente.`);
            this.form.markAsPristine();
            this.router.navigate(['/record-types', rtId]);
          },
          error: () => {
            this.notifications.error('Error al publicar la Versión.');
            this.saving.set(false);
          },
        });
      }
    });
  }

  private populateFromPublished(rt: RecordTypeDto): void {
    const published = rt.versions
      .filter((v) => v.status === 'Published')
      .sort((a, b) => b.versionNumber - a.versionNumber)[0];
    if (!published) return;

    for (const field of published.fieldDefinitions) {
      const optionsArray = this.fb.array<FormGroup>([]);
      if (field.dataType === 'List') {
        for (const opt of field.options) {
          optionsArray.push(this.fb.group({ value: [opt.value, Validators.required] }));
        }
      }
      this.fieldsArray.push(this.fb.group({
        fieldKey: [field.fieldKey, [Validators.required, Validators.pattern(/^[a-z][a-z0-9_]*$/)]],
        name: [field.name, Validators.required],
        label: [field.label, Validators.required],
        dataType: [field.dataType as FieldType, Validators.required],
        isRequired: [field.isRequired],
        options: optionsArray,
        _removed: [false],
      }));
    }
  }
}
