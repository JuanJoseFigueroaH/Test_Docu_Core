import { Component, input } from '@angular/core';
import { ReactiveFormsModule, FormControl } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';

@Component({
  selector: 'app-dynamic-text-field',
  standalone: true,
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule],
  templateUrl: './dynamic-text-field.component.html',
  styleUrl: './dynamic-text-field.component.scss',
})
export class DynamicTextFieldComponent {
  readonly label = input.required<string>();
  readonly control = input.required<FormControl>();
}
