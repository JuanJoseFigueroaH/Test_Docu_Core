import { Component, input } from '@angular/core';
import { ReactiveFormsModule, FormGroup, FormControl, AbstractControl } from '@angular/forms';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { DynamicTextFieldComponent } from './dynamic-text-field.component';
import { DynamicNumberFieldComponent } from './dynamic-number-field.component';
import { DynamicDateFieldComponent } from './dynamic-date-field.component';
import { DynamicSelectFieldComponent } from './dynamic-select-field.component';
import type { FieldDefinitionDto } from '../../models';

@Component({
  selector: 'app-dynamic-form-renderer',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatCheckboxModule,
    DynamicTextFieldComponent,
    DynamicNumberFieldComponent,
    DynamicDateFieldComponent,
    DynamicSelectFieldComponent,
  ],
  templateUrl: './dynamic-form-renderer.component.html',
  styleUrl: './dynamic-form-renderer.component.scss',
})
export class DynamicFormRendererComponent {
  readonly fields = input.required<FieldDefinitionDto[]>();
  readonly form = input.required<FormGroup>();

  asFormControl(ctrl: AbstractControl): FormControl {
    return ctrl as FormControl;
  }
}
