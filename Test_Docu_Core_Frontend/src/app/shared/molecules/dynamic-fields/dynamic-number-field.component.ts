import { Component, input } from '@angular/core';
import { ReactiveFormsModule, FormControl } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';

@Component({
  selector: 'app-dynamic-number-field',
  standalone: true,
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule],
  templateUrl: './dynamic-number-field.component.html',
  styleUrl: './dynamic-number-field.component.scss',
})
export class DynamicNumberFieldComponent {
  readonly label = input.required<string>();
  readonly control = input.required<FormControl>();
}
