import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface ApiRegistration {
  id: number;
  bibNumber: number;
  status: string;         // "Pending" | "Confirmed" | "Cancelled"
  registeredAt: string;
  participant: {
    id: string;
    fullName: string | null;
    email: string;
    phoneNumber: string | null;
    photo: string | null;
  };
  eventId?: number;
  eventTitle?: string;
  eventDate?: string;
}

export interface ApiEventRegistrations {
  eventId: number;
  totalRegistrations: number;
  confirmedRegistrations: number;
  cancelledRegistrations: number;
  registrations: ApiRegistration[];
}

@Injectable({ providedIn: 'root' })
export class RegistrationService {
  private readonly base = `${environment.apiUrl}/registration`;
  private readonly eventBase = `${environment.apiUrl}/event`;

  constructor(private http: HttpClient) {}

  /** Toutes les inscriptions pour un événement (Admin) */
  getByEvent(eventId: number): Observable<ApiEventRegistrations> {
    return this.http.get<ApiEventRegistrations>(`${this.base}/event/${eventId}`);
  }

  /** Confirmer une inscription */
  confirm(id: number): Observable<any> {
    return this.http.put(`${this.base}/${id}/confirm`, {});
  }

  /** Supprimer/refuser une inscription */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
