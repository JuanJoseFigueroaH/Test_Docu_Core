import { Component, input } from '@angular/core';
import { ReactiveFormsModule, FormControl } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatDatepickerModule } from '@angular/material/datepicker';

@Component({
  selector: 'app-dynamic-date-field',
  standalone: true,
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatDatepickerModule],
  templateUrl: './dynamic-date-field.component.html',
  styleUrl: './dynamic-date-field.component.scss',
})
export class DynamicDateFieldComponent {
  readonly label = input.required<string>();
  readonly control = input.required<FormControl>();
}
