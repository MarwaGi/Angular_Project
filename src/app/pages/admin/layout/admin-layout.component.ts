import { Component, HostListener } from '@angular/core';
import { Router, NavigationEnd } from '@angular/router';
import { filter } from 'rxjs/operators';

@Component({
  selector: 'app-admin-layout',
  templateUrl: './admin-layout.component.html',
  styleUrls: ['./admin-layout.component.css']
})
export class AdminLayoutComponent {
  currentPage = 'Dashboard';
  showDropdown = false;
  sidebarCollapsed = false;

  private pageNames: Record<string, string> = {
    '/admin/dashboard':     'Dashboard',
    '/admin/events':        'Événements',
    '/admin/registrations': 'Inscriptions',
    '/admin/results':       'Résultats',
    '/admin/users':         'Utilisateurs',
  };

  constructor(private router: Router) {
    this.router.events
      .pipe(filter(e => e instanceof NavigationEnd))
      .subscribe((e: any) => {
        this.currentPage = this.pageNames[e.urlAfterRedirects] ?? 'Admin';
        this.showDropdown = false;
      });
  }

  toggleDropdown(e: Event) {
    e.stopPropagation();
    this.showDropdown = !this.showDropdown;
  }

  toggleSidebar() {
    this.sidebarCollapsed = !this.sidebarCollapsed;
  }

  @HostListener('document:click')
  closeDropdown() { this.showDropdown = false; }
}
