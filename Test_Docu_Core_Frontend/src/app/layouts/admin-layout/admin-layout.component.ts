import { Component, computed, inject, signal } from '@angular/core';
import { RouterOutlet, RouterLink, RouterLinkActive, Router, NavigationEnd } from '@angular/router';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatListModule } from '@angular/material/list';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import { toSignal } from '@angular/core/rxjs-interop';
import { filter, map } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import { NotificationToastComponent } from '../../shared/organisms/notification-toast/notification-toast.component';

interface NavItem {
  label: string;
  icon: string;
  route: string;
}

@Component({
  selector: 'app-admin-layout',
  standalone: true,
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatSidenavModule,
    MatToolbarModule,
    MatListModule,
    MatIconModule,
    MatButtonModule,
    MatMenuModule,
    MatTooltipModule,
    NotificationToastComponent,
  ],
  templateUrl: './admin-layout.component.html',
  styleUrl: './admin-layout.component.scss',
})
export class AdminLayoutComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly breakpointObserver = inject(BreakpointObserver);

  readonly user = this.auth.user;
  readonly sidenavOpen = signal(true);

  private readonly isMobileObs = this.breakpointObserver
    .observe([Breakpoints.Handset, Breakpoints.TabletPortrait])
    .pipe(map((result) => result.matches));

  readonly isMobile = toSignal(this.isMobileObs, { initialValue: false });

  private readonly routeUrl = toSignal(
    this.router.events.pipe(
      filter((e): e is NavigationEnd => e instanceof NavigationEnd),
      map((e) => e.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );

  private readonly breadcrumbMap: Record<string, string> = {
    'record-types': 'Tipos de Expediente',
    'records': 'Expedientes',
    'search': 'Búsqueda',
    'create': 'Crear',
    'evolve': 'Evolucionar',
    'login': 'Iniciar Sesión',
  };

  readonly breadcrumbs = computed(() => {
    const url = this.routeUrl();
    const segments = url.split('/').filter(Boolean);
    if (segments.length === 0) return ['Inicio'];
    return segments.map((s) => this.breadcrumbMap[s] ?? s);
  });

  readonly navItems: NavItem[] = [
    { label: 'Inicio', icon: 'dashboard', route: '/' },
    { label: 'Tipos de Expediente', icon: 'settings', route: '/record-types' },
    { label: 'Expedientes', icon: 'folder', route: '/records' },
    { label: 'Búsqueda', icon: 'search', route: '/search' },
  ];

  logout(): void {
    this.auth.logout();
  }
}
