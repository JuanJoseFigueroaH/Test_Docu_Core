import { Component, inject, signal, type OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { provideNativeDateAdapter } from '@angular/material/core';
import { RecordService } from '../../../core/services/record.service';
import { RecordTypeService } from '../../../core/services/record-type.service';
import { NotificationService } from '../../../core/services/notification.service';
import { HasUnsavedChanges } from '../../../core/guards/unsaved-changes.guard';
import { DynamicFormRendererComponent } from '../../../shared/molecules/dynamic-fields/dynamic-form-renderer.component';
import {
  RecordTypeDto,
  RecordTypeVersionDto,
  FieldDefinitionDto,
  FieldValueInput,
} from '../../../shared/models';

@Component({
  selector: 'app-record-create',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    DynamicFormRendererComponent,
  ],
  providers: [provideNativeDateAdapter()],
  templateUrl: './record-create.component.html',
  styleUrl: './record-create.component.scss',
})
export class RecordCreateComponent implements OnInit, HasUnsavedChanges {
  private readonly recordService = inject(RecordService);
  private readonly recordTypeService = inject(RecordTypeService);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);
  private readonly fb = inject(FormBuilder);

  readonly saving = signal(false);
  readonly recordTypes = signal<RecordTypeDto[]>([]);
  readonly selectedVersion = signal<RecordTypeVersionDto | null>(null);
  readonly currentFields = signal<FieldDefinitionDto[]>([]);
  readonly dynamicForm = signal<FormGroup | null>(null);
  readonly serverErrors = signal<string[]>([]);

  readonly wrapperForm = this.fb.nonNullable.group({
    title: ['', Validators.required],
  });

  private selectedTypeId = '';
  private idempotencyKey = '';

  ngOnInit(): void {
    this.recordTypeService.getAll().subscribe({
      next: (types) => this.recordTypes.set(types),
    });
  }

  hasUnsavedChanges(): boolean {
    return (this.wrapperForm.dirty || this.dynamicForm()?.dirty === true) && !this.saving();
  }

  onTypeSelected(typeId: string): void {
    this.selectedTypeId = typeId;
    this.idempotencyKey = crypto.randomUUID();
    this.serverErrors.set([]);
    this.recordTypeService.getById(typeId).subscribe({
      next: (detail) => {
        const published = detail.versions
          .filter((v) => v.status === 'Published')
          .sort((a, b) => b.versionNumber - a.versionNumber);
        const version = published[0];
        if (!version) {
          this.notifications.warning('No hay Versión publicada para este tipo.');
          this.dynamicForm.set(null);
          return;
        }
        this.selectedVersion.set(version);
        const fields = [...version.fieldDefinitions]
          .filter((f) => !f.isDeleted)
          .sort((a, b) => a.displayOrder - b.displayOrder);
        this.currentFields.set(fields);
        this.buildDynamicForm(fields);
      },
    });
  }

  cancel(): void {
    this.router.navigate(['/records']);
  }

  onSubmit(): void {
    const form = this.dynamicForm();
    if (!form || form.invalid || this.wrapperForm.invalid) {
      form?.markAllAsTouched();
      this.wrapperForm.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.serverErrors.set([]);
    const values = form.getRawValue() as Record<string, unknown>;
    const fieldValues: FieldValueInput[] = this.currentFields().map((f) => {
      const raw = values[f.fieldKey];
      const fv: FieldValueInput = { fieldKey: f.fieldKey };
      switch (f.dataType) {
        case 'Text':
          fv.textValue = raw != null && raw !== '' ? String(raw) : null;
          break;
        case 'Number':
          fv.numberValue = raw != null && raw !== '' ? Number(raw) : null;
          break;
        case 'Date':
          fv.dateValue = raw instanceof Date ? raw.toISOString().split('T')[0] : (raw ? String(raw) : null);
          break;
        case 'Boolean':
          fv.textValue = raw != null ? String(raw) : null;
          break;
        case 'List':
          fv.optionId = raw ? String(raw) : null;
          break;
      }
      return fv;
    });

    const title = this.wrapperForm.controls.title.value;
    this.recordService
      .create({ recordTypeId: this.selectedTypeId, title, fieldValues }, this.idempotencyKey)
      .subscribe({
        next: (record) => {
          this.saving.set(false);
          this.wrapperForm.markAsPristine();
          form.markAsPristine();
          this.notifications.success(`Expediente ${record.code} creado exitosamente.`);
          this.router.navigate(['/records', record.id]);
        },
        error: (err) => {
          this.saving.set(false);
          if (err.error?.errors) {
            const messages: string[] = [];
            for (const [key, vals] of Object.entries(err.error.errors)) {
              for (const v of vals as string[]) {
                messages.push(`${key}: ${v}`);
              }
            }
            this.serverErrors.set(messages);
          }
        },
      });
  }

  private buildDynamicForm(fields: FieldDefinitionDto[]): void {
    const group: Record<string, unknown> = {};
    for (const f of fields) {
      const validators = f.isRequired ? [Validators.required] : [];
      switch (f.dataType) {
        case 'Boolean':
          group[f.fieldKey] = [false];
          break;
        default:
          group[f.fieldKey] = ['', validators];
          break;
      }
    }
    this.dynamicForm.set(this.fb.group(group));
  }
}
