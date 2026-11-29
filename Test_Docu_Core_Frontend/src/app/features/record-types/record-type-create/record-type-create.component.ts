import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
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
import { MatTabsModule } from '@angular/material/tabs';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RecordTypeService } from '../../../core/services/record-type.service';
import { NotificationService } from '../../../core/services/notification.service';
import { HasUnsavedChanges } from '../../../core/guards/unsaved-changes.guard';
import { DynamicFormRendererComponent } from '../../../shared/molecules/dynamic-fields/dynamic-form-renderer.component';
import type { FieldType, FieldDefinitionDto } from '../../../shared/models';

@Component({
  selector: 'app-record-type-create',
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
    MatTabsModule,
    MatTooltipModule,
    DynamicFormRendererComponent,
  ],
  templateUrl: './record-type-create.component.html',
  styleUrl: './record-type-create.component.scss',
})
export class RecordTypeCreateComponent implements HasUnsavedChanges {
  private readonly service = inject(RecordTypeService);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);
  private readonly fb = inject(FormBuilder);

  readonly saving = signal(false);
  readonly previewFields = signal<FieldDefinitionDto[]>([]);
  readonly previewForm = signal<FormGroup>(this.fb.group({}));
  readonly fieldTypes: FieldType[] = ['Text', 'Number', 'Date', 'Boolean', 'List'];
  activeTab = 0;

  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    prefix: ['', [Validators.required, Validators.maxLength(10), Validators.pattern(/^[A-Za-z][A-Za-z0-9]{1,9}$/)]],
    description: [''],
    fields: this.fb.array<FormGroup>([]),
  });

  get fieldsArray(): FormArray<FormGroup> {
    return this.form.controls.fields;
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty && !this.saving();
  }

  fieldTypeLabel(ft: string): string {
    const labels: Record<string, string> = {
      Text: 'Texto', Number: 'Número', Date: 'Fecha', Boolean: 'Booleano', List: 'Lista',
    };
    return labels[ft] ?? ft;
  }

  addField(): void {
    this.fieldsArray.push(this.fb.group({
      fieldKey: ['', [Validators.required, Validators.pattern(/^[a-z][a-z0-9_]*$/)]],
      name: ['', Validators.required],
      label: ['', Validators.required],
      dataType: ['Text' as FieldType, Validators.required],
      isRequired: [false],
      options: this.fb.array<FormGroup>([]),
    }));
  }

  removeField(index: number): void {
    this.fieldsArray.removeAt(index);
  }

  moveField(index: number, direction: number): void {
    const newIndex = index + direction;
    if (newIndex < 0 || newIndex >= this.fieldsArray.length) return;
    const controls = this.fieldsArray.controls;
    const temp = controls[index];
    controls[index] = controls[newIndex];
    controls[newIndex] = temp;
    this.form.markAsDirty();
  }

  dropField(event: CdkDragDrop<FormGroup[]>): void {
    moveItemInArray(this.fieldsArray.controls, event.previousIndex, event.currentIndex);
    this.form.markAsDirty();
  }

  addOption(fieldIndex: number): void {
    const options = this.getOptionsArray(fieldIndex);
    options.push(this.fb.group({
      value: ['', Validators.required],
    }));
  }

  removeOption(fieldIndex: number, optionIndex: number): void {
    this.getOptionsArray(fieldIndex).removeAt(optionIndex);
  }

  getOptionsArray(fieldIndex: number): FormArray<FormGroup> {
    return this.fieldsArray.at(fieldIndex).get('options') as FormArray<FormGroup>;
  }

  cancel(): void {
    this.router.navigate(['/record-types']);
  }

  onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.fieldsArray.length === 0) {
      this.notifications.warning('Agrega al menos un campo.');
      return;
    }

    this.saving.set(true);
    const raw = this.form.getRawValue();

    this.service
      .create({
        name: raw.name,
        prefix: raw.prefix,
        description: raw.description || null,
        fields: raw.fields.map((f, i) => ({
          fieldKey: f['fieldKey'],
          name: f['name'],
          label: f['label'] || f['name'],
          dataType: f['dataType'] as string,
          isRequired: f['isRequired'] as boolean,
          displayOrder: i + 1,
          defaultValue: null,
          validationPattern: null,
          options: f['dataType'] === 'List'
            ? (f['options'] as { value: string }[]).map((o, oi) => ({ value: o.value, displayOrder: oi + 1 }))
            : [],
        })),
      })
      .subscribe({
        next: (result) => {
          this.saving.set(false);
          this.form.markAsPristine();
          this.notifications.success(`Tipo "${result.name}" creado exitosamente.`);
          this.router.navigate(['/record-types', result.id]);
        },
        error: () => {
          this.saving.set(false);
        },
      });
  }

  showPreview(): void {
    this.buildPreview();
    this.activeTab = 1;
  }

  buildPreview(): void {
    const raw = this.form.getRawValue();
    const fields: FieldDefinitionDto[] = raw.fields.map((f, i) => ({
      id: `preview-${i}`,
      fieldKey: f['fieldKey'] || `field_${i}`,
      name: f['name'] || '',
      label: f['label'] || f['name'] || `Campo ${i + 1}`,
      dataType: f['dataType'] as string,
      isRequired: f['isRequired'] as boolean,
      displayOrder: i + 1,
      defaultValue: null,
      validationPattern: null,
      isDeleted: false,
      options: f['dataType'] === 'List'
        ? (f['options'] as { value: string }[]).map((o, oi) => ({
          id: `opt-${i}-${oi}`,
          value: o.value,
          displayOrder: oi + 1,
          isActive: true,
        }))
        : [],
    }));

    const group: Record<string, unknown> = {};
    for (const fd of fields) {
      const validators = fd.isRequired ? [Validators.required] : [];
      if (fd.dataType === 'Boolean') {
        group[fd.fieldKey] = [false];
      } else {
        group[fd.fieldKey] = ['', validators];
      }
    }

    this.previewFields.set(fields);
    this.previewForm.set(this.fb.group(group));
  }
}
