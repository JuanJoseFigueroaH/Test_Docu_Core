import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';
import { unsavedChangesGuard } from '../../core/guards/unsaved-changes.guard';

export const RECORD_TYPE_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./record-type-list/record-type-list.component').then(
        (m) => m.RecordTypeListComponent,
      ),
  },
  {
    path: 'create',
    loadComponent: () =>
      import('./record-type-create/record-type-create.component').then(
        (m) => m.RecordTypeCreateComponent,
      ),
    canActivate: [roleGuard('Admin', 'Editor')],
    canDeactivate: [unsavedChangesGuard],
  },
  {
    path: ':id',
    loadComponent: () =>
      import('./record-type-detail/record-type-detail.component').then(
        (m) => m.RecordTypeDetailComponent,
      ),
  },
  {
    path: ':id/evolve',
    loadComponent: () =>
      import('./record-type-evolve/record-type-evolve.component').then(
        (m) => m.RecordTypeEvolveComponent,
      ),
    canActivate: [roleGuard('Admin', 'Editor')],
    canDeactivate: [unsavedChangesGuard],
  },
];
