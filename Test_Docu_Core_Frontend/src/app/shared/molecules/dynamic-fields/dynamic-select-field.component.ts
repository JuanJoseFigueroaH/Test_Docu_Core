import { Component, input } from '@angular/core';
import { ReactiveFormsModule, FormControl } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import type { FieldOptionDto } from '../../models';

@Component({
  selector: 'app-dynamic-select-field',
  standalone: true,
  imports: [ReactiveFormsModule, MatFormFieldModule, MatSelectModule],
  templateUrl: './dynamic-select-field.component.html',
  styleUrl: './dynamic-select-field.component.scss',
})
export class DynamicSelectFieldComponent {
  readonly label = input.required<string>();
  readonly control = input.required<FormControl>();
  readonly options = input.required<FieldOptionDto[]>();
  readonly required = input(false);
}