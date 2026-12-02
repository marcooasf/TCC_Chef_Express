import { Component, computed, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { ROLE_LABELS } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { BrandMark } from '../../shared/brand-mark/brand-mark';

interface NavLink {
  path: string;
  label: string;
  icon: string;
}

@Component({
  selector: 'app-header',
  imports: [
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    MatDividerModule,
    RouterLink,
    RouterLinkActive,
    BrandMark,
  ],
  templateUrl: './header.html',
  styleUrl: './header.scss',
})
export class Header {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly user = this.auth.user;
  protected readonly roleLabel = computed(() => {
    const user = this.user();
    return user ? ROLE_LABELS[user.role] : '';
  });
  protected readonly initials = computed(() => {
    const parts = (this.user()?.name ?? '').trim().split(/\s+/).filter(Boolean);
    const first = parts[0]?.[0] ?? '';
    const last = parts.length > 1 ? parts[parts.length - 1][0] : '';
    return (first + last).toUpperCase();
  });

  /** Main navigation, by profile. */
  protected readonly links = computed<NavLink[]>(() => {
    const user = this.user();
    const links: NavLink[] = [
      { path: '/buscar', label: 'Buscar profissionais', icon: 'manage_search' },
    ];
    if (user) links.push({ path: '/pedidos', label: 'Meus pedidos', icon: 'forum' });
    if (user?.role === 'Professional') {
      links.push({ path: '/meu-perfil', label: 'Meu perfil e agenda', icon: 'calendar_month' });
    }
    return links;
  });

  protected logout(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/');
  }
}
