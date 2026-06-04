import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface ApiEvent {
  id: number;
  title: string;
  description: string | null;
  type: string | null;
  dateTime: string;
  location: string | null;
  distanceKm: number;
  poster: string | null;
  organizer: { id: string; fullName: string; photo: string | null } | null;
  participantsCount: number;
  hasResults: boolean;
  isRegistrationOpen: boolean;
}

@Injectable({ providedIn: 'root' })
export class EventService {
  private readonly base = `${environment.apiUrl}/event`;

  constructor(private http: HttpClient) {}

  getAll(): Observable<ApiEvent[]> {
    return this.http.get<ApiEvent[]>(this.base);
  }

  create(formData: FormData): Observable<any> {
    return this.http.post(this.base, formData);
  }

  update(id: number, formData: FormData): Observable<any> {
    return this.http.put(`${this.base}/${id}`, formData);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }

  /** Construit un FormData depuis les champs du formulaire */
  buildFormData(fields: {
    title: string;
    description: string;
    type: string;
    dateTime: string;       // ISO string "2026-09-15T08:00"
    location: string;
    distanceKm: number;
    posterFile?: File | null;
  }): FormData {
    const fd = new FormData();
    fd.append('Title', fields.title);
    fd.append('Description', fields.description || '');
    fd.append('Type', fields.type);
    fd.append('DateTime', fields.dateTime);
    fd.append('Location', fields.location);
    fd.append('DistanceKm', fields.distanceKm.toString());
    if (fields.posterFile) {
      fd.append('PosterFile', fields.posterFile, fields.posterFile.name);
    }
    return fd;
  }
}
