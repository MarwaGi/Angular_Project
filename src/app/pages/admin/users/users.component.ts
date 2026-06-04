import { Component, OnInit } from '@angular/core';
import { AuthService, ApiUser } from '../../../services/auth.service';

interface User {
  id: string;
  name: string;
  email: string;
  phone: string;
  role: 'Admin' | 'Participant';
  regs: number;
  color: string;
}

@Component({
  selector: 'app-admin-users',
  templateUrl: './users.component.html',
  styleUrls: ['./users.component.css']
})
export class AdminUsersComponent implements OnInit {
  isLoading = false;
  errorMessage = '';
  modalOpen = false;
  modalMode: 'add' | 'edit' | 'delete' | null = null;
  selectedUser: User | null = null;

  // Search & filter
  searchQuery = '';
  filterRole = '';

  // Form fields
  formName     = '';
  formEmail    = '';
  formPhone    = '';
  formRole: 'Admin' | 'Participant' = 'Participant';
  formPassword = '';

  users: User[] = [];

  constructor(private authService: AuthService) {}

  ngOnInit(): void {
    this.loadUsers();
  }

  loadUsers(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.authService.getUsers().subscribe({
      next: users => {
        this.users = users.map(user => this.mapUser(user));
        this.isLoading = false;
      },
      error: error => {
        this.isLoading = false;
        this.errorMessage = error?.error || 'Impossible de charger les utilisateurs';
      }
    });
  }

  private mapUser(user: ApiUser): User {
    const role = user.roles?.includes('Admin') ? 'Admin'
               : user.roles?.includes('Organizer') ? 'Organizer' as any
               : 'Participant';

    return {
      id: user.id,
      name: user.fullName || user.email || 'Utilisateur',
      email: user.email,
      phone: user.phoneNumber || '',
      role: role === 'Organizer' ? 'Participant' : role,
      regs: 0,
      color: role === 'Admin' ? '#004E89' : this.randomColor(),
    };
  }

  get filteredUsers(): User[] {
    return this.users.filter(u => {
      const q = this.searchQuery.toLowerCase();
      const matchSearch = !this.searchQuery
        || u.name.toLowerCase().includes(q)
        || u.email.toLowerCase().includes(q);
      const matchRole = !this.filterRole || u.role === this.filterRole;
      return matchSearch && matchRole;
    });
  }

  private randomColor(): string {
    const colors = ['#FF6B35', '#004E89', '#1A659E'];
    return colors[Math.floor(Math.random() * colors.length)];
  }

  openModal(mode: 'add' | 'edit' | 'delete', user: User | null = null): void {
    this.modalMode   = mode;
    this.selectedUser = user;
    if (mode === 'add') {
      this.formName     = '';
      this.formEmail    = '';
      this.formPhone    = '';
      this.formRole     = 'Participant';
      this.formPassword = '';
    } else if (mode === 'edit' && user) {
      this.formName     = user.name;
      this.formEmail    = user.email;
      this.formPhone    = user.phone;
      this.formRole     = user.role;
      this.formPassword = '';
    }
    this.modalOpen = true;
  }

  closeModal(): void {
    this.modalOpen    = false;
    this.modalMode    = null;
    this.selectedUser = null;
  }

  submitModal(): void {
    if (this.modalMode === 'add') {
      this.errorMessage = '';
      this.authService.registerByAdmin({
        fullName: this.formName,
        email: this.formEmail,
        phoneNumber: this.formPhone,
        password: this.formPassword,
        role: this.formRole,
      }).subscribe({
        next: () => {
          this.closeModal();
          this.loadUsers();
        },
        error: error => {
          this.errorMessage = error?.error || 'Impossible de créer cet utilisateur';
        }
      });
      return;
    } else if (this.modalMode === 'edit' && this.selectedUser) {
      this.errorMessage = '';
      this.authService.updateUserRole(this.selectedUser.id, this.formRole).subscribe({
        next: () => {
          this.closeModal();
          this.loadUsers();
        },
        error: error => {
          this.errorMessage = error?.error || 'Impossible de mettre à jour le rôle';
        }
      });
      return;
    } else if (this.modalMode === 'delete' && this.selectedUser) {
      this.errorMessage = '';
      this.authService.deleteUser(this.selectedUser.id).subscribe({
        next: () => {
          this.closeModal();
          this.loadUsers();
        },
        error: error => {
          this.errorMessage = error?.error || 'Impossible de supprimer cet utilisateur';
        }
      });
      return;
    }
    this.closeModal();
  }
}
