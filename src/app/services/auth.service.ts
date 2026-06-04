import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  fullName: string;
  email: string;
  password: string;
  confirmPassword: string;
  phoneNumber?: string;
  photo?: string;
}

export interface AdminCreateUserRequest {
  fullName: string;
  email: string;
  password: string;
  phoneNumber?: string;
  role: string;
  photo?: string;
}

export interface AuthResponse {
  token: string;
  expiration: string;
  username: string;
  role: string;
}

export interface ApiUser {
  id: string;
  fullName: string;
  email: string;
  phoneNumber: string | null;
  photo: string | null;
  roles: string[];
}

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly storageTokenKey = 'raceconnect_token';
  private readonly storageRoleKey = 'raceconnect_role';
  private readonly storageUserKey = 'raceconnect_username';

  constructor(private http: HttpClient) {}

  login(payload: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${environment.apiUrl}/account/login`, payload);
  }

  register(payload: RegisterRequest): Observable<string> {
    return this.http.post(`${environment.apiUrl}/account/register`, payload, { responseType: 'text' });
  }

  registerByAdmin(payload: AdminCreateUserRequest): Observable<{ message: string; userId: string }> {
    return this.http.post<{ message: string; userId: string }>(`${environment.apiUrl}/account/register-by-admin`, payload);
  }

  getUsers(): Observable<ApiUser[]> {
    return this.http.get<ApiUser[]>(`${environment.apiUrl}/account/users`);
  }

  updateUserRole(id: string, newRole: string): Observable<string> {
    return this.http.put(`${environment.apiUrl}/account/users/${id}/role`, JSON.stringify(newRole), {
      headers: { 'Content-Type': 'application/json' },
      responseType: 'text',
    });
  }

  deleteUser(id: string): Observable<void> {
    return this.http.delete<void>(`${environment.apiUrl}/account/users/${id}`);
  }

  storeSession(response: AuthResponse): void {
    localStorage.setItem(this.storageTokenKey, response.token);
    localStorage.setItem(this.storageRoleKey, response.role);
    localStorage.setItem(this.storageUserKey, response.username);
  }

  getToken(): string | null {
    return localStorage.getItem(this.storageTokenKey);
  }

  getRole(): string | null {
    return localStorage.getItem(this.storageRoleKey);
  }

  logout(): void {
    localStorage.removeItem(this.storageTokenKey);
    localStorage.removeItem(this.storageRoleKey);
    localStorage.removeItem(this.storageUserKey);
  }
}