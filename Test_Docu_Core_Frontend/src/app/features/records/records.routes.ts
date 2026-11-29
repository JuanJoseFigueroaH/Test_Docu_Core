import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';
import { unsavedChangesGuard } from '../../core/guards/unsaved-changes.guard';

export const RECORD_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./record-list/record-list.component').then((m) => m.RecordListComponent),
  },
  {
    path: 'create',
    loadComponent: () =>
      import('./record-create/record-create.component').then((m) => m.RecordCreateComponent),
    canActivate: [roleGuard('Admin', 'Editor')],
    canDeactivate: [unsavedChangesGuard],
  },
  {
    path: ':id',
    loadComponent: () =>
      import('./record-detail/record-detail.component').then((m) => m.RecordDetailComponent),
  },
];
