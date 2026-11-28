import { Component, input } from '@angular/core';
import { SpinnerComponent } from '../../atoms/spinner/spinner.component';
import { EmptyStateComponent } from '../../atoms/empty-state/empty-state.component';

@Component({
  selector: 'app-page-template',
  standalone: true,
  imports: [SpinnerComponent, EmptyStateComponent],
  templateUrl: './page-template.component.html',
})
export class PageTemplateComponent {
  readonly loading = input(false);
  readonly error = input<string | null>(null);
  readonly empty = input(false);
  readonly errorTitle = input('Error');
  readonly emptyIcon = input('inbox');
  readonly emptyTitle = input('Sin datos');
  readonly emptyMessage = input('No hay elementos para mostrar.');
}
