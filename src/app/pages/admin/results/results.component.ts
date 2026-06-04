import { Component, OnInit } from '@angular/core';
import { forkJoin } from 'rxjs';
import { catchError, of } from 'rxjs';
import { ResultService, ApiResult } from '../../../services/result.service';
import { EventService, ApiEvent } from '../../../services/event.service';
import { AuthService, ApiUser } from '../../../services/auth.service';

interface Result {
  id: number;
  rank: number;
  bib: number;
  name: string;
  event: string;
  eventId: number;
  userId: string;
  category: string;
  time: string;
  finishTimeSec: number;
  initials: string;
  color: string;
  isStatic?: boolean;
}

interface ParticipantOption {
  userId: string;
  name: string;
  bib: number;
}

@Component({
  selector: 'app-admin-results',
  standalone: false,
  templateUrl: './results.component.html',
  styleUrls: ['./results.component.css']
})
export class AdminResultsComponent implements OnInit {

  isLoading = false;
  isSaving  = false;
  modalOpen = false;
  modalMode: 'publish' | 'add' | 'edit' | 'delete' | null = null;
  selectedResult: Result | null = null;

  searchQuery    = '';
  filterEvent    = '';
  filterCategory = '';

  toastVisible = false;
  toastMessage = '';

  // Champs du formulaire
  formUserId   = '';
  formEventId  = 0;
  formBib      = '';
  formTime     = '';
  formCategory = 'Homme';

  // Listes pour les selects
  apiEvents: ApiEvent[]                  = [];
  participantOptions: ParticipantOption[] = [];
  loadingParticipants                    = false;

  // Participants statiques (fallback si backend vide)
  private staticParticipants: ParticipantOption[] = [
    { userId: 'static-1', name: 'Ali Ben Salah',  bib: 101 },
    { userId: 'static-2', name: 'Youssef Mrad',   bib: 203 },
    { userId: 'static-3', name: 'Ines Hamdi',      bib: 158 },
    { userId: 'static-4', name: 'Sana Karray',     bib: 47  },
    { userId: 'static-5', name: 'Karim Trabelsi',  bib: 312 },
    { userId: 'static-6', name: 'Mariem Belhaj',   bib: 77  },
    { userId: 'static-7', name: 'Omar Ferjani',    bib: 55  },
    { userId: 'static-8', name: 'Rim Gharbi',      bib: 11  },
    { userId: 'static-9', name: 'Hamza Bnina',     bib: 23  },
  ];

  results: Result[] = [];

  private staticData: Result[] = [
    { id: -1, rank: 1, bib: 101, name: 'Ali Ben Salah',  event: 'Marathon Tunis 2026', eventId: 0, userId: 'static-1', category: 'Homme',  time: '2:38:14', finishTimeSec: 9494,  initials: 'AB', color: '#FF6B35', isStatic: true },
    { id: -2, rank: 2, bib: 203, name: 'Youssef Mrad',   event: 'Marathon Tunis 2026', eventId: 0, userId: 'static-2', category: 'Homme',  time: '2:41:52', finishTimeSec: 9712,  initials: 'YM', color: '#004E89', isStatic: true },
    { id: -3, rank: 3, bib: 158, name: 'Ines Hamdi',      event: 'Marathon Tunis 2026', eventId: 0, userId: 'static-3', category: 'Femme',  time: '2:55:07', finishTimeSec: 10507, initials: 'IH', color: '#1A659E', isStatic: true },
    { id: -4, rank: 4, bib: 47,  name: 'Sana Karray',     event: 'Marathon Tunis 2026', eventId: 0, userId: 'static-4', category: 'Femme',  time: '3:02:31', finishTimeSec: 10951, initials: 'SK', color: '#FF6B35', isStatic: true },
    { id: -5, rank: 5, bib: 312, name: 'Karim Trabelsi',  event: 'Marathon Tunis 2026', eventId: 0, userId: 'static-5', category: 'Homme',  time: '3:10:18', finishTimeSec: 11418, initials: 'KT', color: '#004E89', isStatic: true },
    { id: -6, rank: 6, bib: 77,  name: 'Mariem Belhaj',   event: 'Marathon Tunis 2026', eventId: 0, userId: 'static-6', category: 'Femme',  time: '3:14:44', finishTimeSec: 11684, initials: 'MB', color: '#1A659E', isStatic: true },
    { id: -7, rank: 7, bib: 55,  name: 'Omar Ferjani',    event: 'Marathon Tunis 2026', eventId: 0, userId: 'static-7', category: 'Junior', time: '3:22:59', finishTimeSec: 12179, initials: 'OF', color: '#FF6B35', isStatic: true },
    { id: -8, rank: 1, bib: 11,  name: 'Rim Gharbi',      event: 'Trail Bizerte',       eventId: 0, userId: 'static-8', category: 'Femme',  time: '1:22:05', finishTimeSec: 4925,  initials: 'RG', color: '#004E89', isStatic: true },
    { id: -9, rank: 2, bib: 23,  name: 'Hamza Bnina',     event: 'Trail Bizerte',       eventId: 0, userId: 'static-9', category: 'Homme',  time: '1:25:30', finishTimeSec: 5130,  initials: 'HB', color: '#1A659E', isStatic: true },
  ];

  private colors = ['#FF6B35', '#004E89', '#1A659E'];

  constructor(
    private resultService: ResultService,
    private eventService: EventService,
    private authService: AuthService
  ) {}

  ngOnInit(): void {
    this.loadAll();
  }

  // ─── Chargement ──────────────────────────────────────────────
  loadAll(): void {
    this.isLoading = true;
    forkJoin({
      results: this.resultService.getAll().pipe(catchError(() => of([] as ApiResult[]))),
      events:  this.eventService.getAll().pipe(catchError(() => of([] as ApiEvent[])))
    }).subscribe(({ results, events }) => {
      this.apiEvents = events;

      if (results.length === 0) {
        this.results = [...this.staticData];
      } else {
        const backendEvents = new Set(results.map(r => r.eventTitle));
        const filteredStatic = this.staticData.filter(s => !backendEvents.has(s.event));
        this.results = [...results.map(r => this.mapResult(r)), ...filteredStatic];
        this.recalcRanks();
      }
      this.isLoading = false;
    });
  }

  private mapResult(r: ApiResult): Result {
    const time    = ResultService.formatTime(r.finishTime);
    const words   = (r.fullName || 'IN CO').split(' ');
    const initials = (words[0][0] + (words[1]?.[0] ?? '')).toUpperCase();
    return {
      id: r.id,
      rank: r.rank ?? 0,
      bib: r.bibNumber,
      name: r.fullName || 'Inconnu',
      event: r.eventTitle,
      eventId: r.eventId,
      userId: r.userId,
      category: r.category || 'Homme',
      time,
      finishTimeSec: r.finishTime,
      initials,
      color: this.colors[Math.abs(r.id) % this.colors.length],
      isStatic: false
    };
  }

  // ─── Selects dynamiques ───────────────────────────────────────
  onEventChange(): void {
    if (!this.formEventId) {
      this.participantOptions = [...this.staticParticipants];
      return;
    }
    this.loadingParticipants = true;
    this.authService.getUsers().pipe(catchError(() => of([] as ApiUser[]))).subscribe(users => {
      if (users.length > 0) {
        this.participantOptions = users
          .filter(u => !u.roles?.includes('Admin'))
          .map((u, i) => ({
            userId: u.id,
            name:   u.fullName || u.email,
            bib:    i + 1
          }));
      } else {
        this.participantOptions = [...this.staticParticipants];
      }
      this.formUserId = '';
      this.formBib    = '';
      this.loadingParticipants = false;
    });
  }

  onParticipantChange(): void {
    const found = this.participantOptions.find(p => p.userId === this.formUserId);
    if (found) this.formBib = String(found.bib);
  }

  // ─── Filtres ──────────────────────────────────────────────────
  get filteredResults(): Result[] {
    return this.results.filter(r => {
      const matchSearch   = !this.searchQuery    || r.name.toLowerCase().includes(this.searchQuery.toLowerCase());
      const matchEvent    = !this.filterEvent    || r.event === this.filterEvent;
      const matchCategory = !this.filterCategory || r.category === this.filterCategory;
      return matchSearch && matchEvent && matchCategory;
    });
  }

  get uniqueEvents(): string[] {
    return [...new Set(this.results.map(r => r.event))];
  }

  // ─── Utilitaires ──────────────────────────────────────────────
  private recalcRanks(): void {
    const byEvent = new Map<string, Result[]>();
    this.results.forEach(r => {
      if (!byEvent.has(r.event)) byEvent.set(r.event, []);
      byEvent.get(r.event)!.push(r);
    });
    byEvent.forEach(group => {
      group.sort((a, b) => a.finishTimeSec - b.finishTimeSec);
      group.forEach((r, i) => r.rank = i + 1);
    });
  }

  private initialsFrom(name: string): string {
    return name.split(' ').map(w => w[0]).slice(0, 2).join('').toUpperCase();
  }

  // ─── Modal ────────────────────────────────────────────────────
  openModal(mode: 'publish' | 'add' | 'edit' | 'delete', result: Result | null = null): void {
    this.modalMode      = mode;
    this.selectedResult = result;

    if (mode === 'add') {
      this.formUserId   = '';
      this.formEventId  = this.apiEvents[0]?.id || 0;
      this.formBib      = '';
      this.formTime     = '';
      this.formCategory = 'Homme';
      this.participantOptions = [...this.staticParticipants];
      if (this.formEventId) this.onEventChange();
    } else if (mode === 'edit' && result) {
      this.formUserId   = result.userId;
      this.formEventId  = result.eventId;
      this.formBib      = String(result.bib);
      this.formTime     = result.time;
      this.formCategory = result.category;
      this.participantOptions = result.isStatic
        ? [...this.staticParticipants]
        : [{ userId: result.userId, name: result.name, bib: result.bib }];
    }
    this.modalOpen = true;
  }

  closeModal(): void {
    this.modalOpen = false;
    this.modalMode = null;
    this.selectedResult = null;
  }

  submitModal(): void {

    if (this.modalMode === 'add') {
      const participant = this.participantOptions.find(p => p.userId === this.formUserId);
      const event       = this.apiEvents.find(e => e.id === this.formEventId);
      const sec         = ResultService.parseTime(this.formTime);
      const name        = participant?.name || 'Inconnu';

      if (!this.formUserId || !this.formEventId || !this.formTime) {
        this.showToast('Veuillez remplir tous les champs obligatoires');
        return;
      }

      this.isSaving = true;

      // Calculer le rang provisoire pour cet événement
      const sameEvent = this.results.filter(r => r.eventId === this.formEventId);
      const provisionalRank = sameEvent.length + 1;

      const dto = [{
        userId:     this.formUserId,
        finishTime: sec,
        rank:       provisionalRank,
        category:   this.formCategory
      }];

      this.resultService.save(this.formEventId, dto).subscribe({
        next: () => {
          this.isSaving = false;
          this.showToast('Résultat enregistré !');
          this.closeModal();
          this.loadAll(); // recharger depuis le backend
        },
        error: () => {
          // Si backend échoue (ex: pas d'inscription confirmée), ajouter localement
          this.results.push({
            id: 0, rank: 0,
            bib:      parseInt(this.formBib, 10) || participant?.bib || 0,
            name, event: event?.title || '', eventId: this.formEventId,
            userId: this.formUserId, category: this.formCategory,
            time: this.formTime, finishTimeSec: sec,
            initials: this.initialsFrom(name),
            color: this.colors[Math.floor(Math.random() * this.colors.length)],
            isStatic: false
          });
          this.recalcRanks();
          this.isSaving = false;
          this.closeModal();
        }
      });
      return;
    }

    if (this.modalMode === 'edit' && this.selectedResult) {
      if (this.selectedResult.isStatic) {
        this.selectedResult.bib           = parseInt(this.formBib) || this.selectedResult.bib;
        this.selectedResult.time          = this.formTime;
        this.selectedResult.finishTimeSec = ResultService.parseTime(this.formTime);
        this.selectedResult.category      = this.formCategory;
        this.recalcRanks();
        this.closeModal();
        return;
      }
      this.isSaving = true;
      this.resultService.update(this.selectedResult.id, {
        finishTime: ResultService.parseTime(this.formTime),
        rank:       this.selectedResult.rank,
        category:   this.formCategory
      }).subscribe({
        next: () => {
          this.selectedResult!.time          = this.formTime;
          this.selectedResult!.finishTimeSec = ResultService.parseTime(this.formTime);
          this.selectedResult!.category      = this.formCategory;
          this.recalcRanks();
          this.isSaving = false;
          this.closeModal();
        },
        error: () => { this.isSaving = false; }
      });
      return;
    }

    if (this.modalMode === 'delete' && this.selectedResult) {
      if (this.selectedResult.isStatic || this.selectedResult.id <= 0) {
        this.results = this.results.filter(r => r !== this.selectedResult);
        this.recalcRanks();
        this.closeModal();
        return;
      }
      this.isSaving = true;
      this.resultService.delete(this.selectedResult.id).subscribe({
        next: () => {
          this.results = this.results.filter(r => r !== this.selectedResult);
          this.recalcRanks();
          this.isSaving = false;
          this.closeModal();
        },
        error: () => { this.isSaving = false; }
      });
      return;
    }

    if (this.modalMode === 'publish') {
      this.showToast('Résultats publiés !');
      this.closeModal();
    }
  }

  showToast(message: string): void {
    this.toastMessage = message;
    this.toastVisible = true;
    setTimeout(() => { this.toastVisible = false; }, 3000);
  }
}
