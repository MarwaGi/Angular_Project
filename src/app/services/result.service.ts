import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface ApiResult {
  id: number;
  eventId: number;
  userId: string;
  bibNumber: number;
  fullName: string;
  finishTime: number;    // en secondes
  rank: number | null;
  category: string | null;
  eventTitle: string;
}

export interface PublishResultDTO {
  userId: string;
  finishTime: number;
  rank: number;
  category: string;
}

export interface UpdateResultDTO {
  finishTime?: number;
  rank?: number;
  category?: string;
}

@Injectable({ providedIn: 'root' })
export class ResultService {
  private readonly base = `${environment.apiUrl}/result`;

  constructor(private http: HttpClient) {}

  /** Tous les résultats (Admin) — GET /api/result/all */
  getAll(): Observable<ApiResult[]> {
    return this.http.get<ApiResult[]>(`${this.base}/all`);
  }

  /** Créer/sauvegarder résultat(s) pour un événement — POST /api/result/event/{id}/save */
  save(eventId: number, results: PublishResultDTO[]): Observable<any> {
    return this.http.post(`${this.base}/event/${eventId}/save`, results);
  }

  /** Mettre à jour un résultat — PUT /api/result/{id} */
  update(id: number, dto: UpdateResultDTO): Observable<any> {
    return this.http.put(`${this.base}/${id}`, dto);
  }

  /** Supprimer un résultat — DELETE /api/result/{id} */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }

  /** Convertir secondes → "H:MM:SS" */
  static formatTime(seconds: number): string {
    if (!seconds || seconds <= 0) return '—';
    const h = Math.floor(seconds / 3600);
    const m = Math.floor((seconds % 3600) / 60);
    const s = seconds % 60;
    return `${h}:${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`;
  }

  /** Convertir "H:MM:SS" ou "MM:SS" → secondes */
  static parseTime(timeStr: string): number {
    if (!timeStr || timeStr === '—') return 0;
    const parts = timeStr.split(':').map(Number);
    if (parts.length === 3) return parts[0] * 3600 + parts[1] * 60 + parts[2];
    if (parts.length === 2) return parts[0] * 60  + parts[1];
    return 0;
  }
}
