import { Component, OnInit } from '@angular/core';
import { EventService, ApiEvent } from '../../../services/event.service';
import { RegistrationService, ApiRegistration } from '../../../services/registration.service';

interface Registration {
  id: number;
  initials: string;
  name: string;
  bib: string;
  event: string;
  eventId: number;
  date: string;
  color: string;
  status: 'pending' | 'approved' | 'rejected';
  isStatic?: boolean;   // true = donnée statique de démo
}

@Component({
  selector: 'app-admin-registrations',
  templateUrl: './registrations.component.html',
  styleUrls: ['./registrations.component.css']
})
export class AdminRegistrationsComponent implements OnInit {
  modalOpen = false;
  modalMode: 'approve' | 'reject' | null = null;
  selectedRegistration: Registration | null = null;
  isLoading = false;
  isSaving  = false;
  errorMessage = '';

  // Search & filter
  searchQuery   = '';
  filterStatus  = '';
  filterEvent   = '';

  // Données mixtes (backend + statiques)
  registrations: Registration[] = [];
  events: ApiEvent[] = [];

  // Données statiques de démo (affichées si le backend est vide)
  private staticData: Registration[] = [
    { id: -1,  initials: 'AB', name: 'Ali Ben Salah',   bib: 'A-101', eventId: 0, event: 'Marathon Tunis 2026',  date: '15 Sep 2026', color: '#FF6B35', status: 'approved', isStatic: true },
    { id: -2,  initials: 'YM', name: 'Youssef Mrad',    bib: 'A-102', eventId: 0, event: 'Marathon Tunis 2026',  date: '15 Sep 2026', color: '#004E89', status: 'approved', isStatic: true },
    { id: -3,  initials: 'IH', name: 'Ines Hamdi',       bib: 'A-103', eventId: 0, event: 'Marathon Tunis 2026',  date: '15 Sep 2026', color: '#1A659E', status: 'pending',  isStatic: true },
    { id: -4,  initials: 'SK', name: 'Sana Karray',      bib: 'A-104', eventId: 0, event: 'Marathon Tunis 2026',  date: '15 Sep 2026', color: '#FF6B35', status: 'approved', isStatic: true },
    { id: -5,  initials: 'KT', name: 'Karim Trabelsi',   bib: 'B-201', eventId: 0, event: 'Trail Bizerte',        date: '22 Oct 2026', color: '#004E89', status: 'pending',  isStatic: true },
    { id: -6,  initials: 'MB', name: 'Mariem Belhaj',    bib: 'B-202', eventId: 0, event: 'Trail Bizerte',        date: '22 Oct 2026', color: '#1A659E', status: 'approved', isStatic: true },
    { id: -7,  initials: 'OF', name: 'Omar Ferjani',     bib: 'B-203', eventId: 0, event: 'Trail Bizerte',        date: '22 Oct 2026', color: '#FF6B35', status: 'rejected', isStatic: true },
    { id: -8,  initials: 'RG', name: 'Rim Gharbi',       bib: 'C-301', eventId: 0, event: 'Course 10km Sfax',     date: '05 Nov 2026', color: '#004E89', status: 'approved', isStatic: true },
    { id: -9,  initials: 'HB', name: 'Hamza Bnina',      bib: 'C-302', eventId: 0, event: 'Course 10km Sfax',     date: '05 Nov 2026', color: '#1A659E', status: 'pending',  isStatic: true },
    { id: -10, initials: 'NA', name: 'Nour Ayari',       bib: 'C-303', eventId: 0, event: 'Course 10km Sfax',     date: '05 Nov 2026', color: '#FF6B35', status: 'approved', isStatic: true },
    { id: -11, initials: 'SL', name: 'Salma Lahmar',     bib: 'D-401', eventId: 0, event: 'Semi-Marathon Sousse', date: '12 Jan 2027', color: '#004E89', status: 'pending',  isStatic: true },
    { id: -12, initials: 'MK', name: 'Mohamed Khlifi',   bib: 'D-402', eventId: 0, event: 'Semi-Marathon Sousse', date: '12 Jan 2027', color: '#1A659E', status: 'approved', isStatic: true },
    { id: -13, initials: 'WB', name: 'Walid Bouaziz',    bib: 'E-501', eventId: 0, event: 'Sprint Nabeul',        date: '28 Fév 2027', color: '#FF6B35', status: 'pending',  isStatic: true },
    { id: -14, initials: 'DM', name: 'Dorra Mansouri',   bib: 'E-502', eventId: 0, event: 'Sprint Nabeul',        date: '28 Fév 2027', color: '#004E89', status: 'approved', isStatic: true },
  ];

  private colors = ['#FF6B35', '#004E89', '#1A659E'];

  constructor(
    private regService: RegistrationService,
    private eventService: EventService
  ) {}

  ngOnInit(): void {
    this.loadAll();
  }

  loadAll(): void {
    this.isLoading = true;
    this.errorMessage = '';

    // Charger les événements d'abord pour savoir quels eventIds fetcher
    this.eventService.getAll().subscribe({
      next: evts => {
        this.events = evts;
        if (evts.length === 0) {
          // Pas d'événements en base → afficher les statiques
          this.registrations = [...this.staticData];
          this.isLoading = false;
          return;
        }
        // Charger les inscriptions pour chaque événement
        this.loadRegistrationsFromBackend(evts);
      },
      error: () => {
        // Backend inaccessible → fallback statique
        this.registrations = [...this.staticData];
        this.isLoading = false;
      }
    });
  }

  private loadRegistrationsFromBackend(evts: ApiEvent[]): void {
    const allBackend: Registration[] = [];
    let remaining = evts.length;

    evts.forEach(evt => {
      this.regService.getByEvent(evt.id).subscribe({
        next: data => {
          const mapped = (data.registrations || []).map(r => this.mapReg(r, evt));
          allBackend.push(...mapped);
          remaining--;
          if (remaining === 0) this.finalize(allBackend);
        },
        error: () => {
          remaining--;
          if (remaining === 0) this.finalize(allBackend);
        }
      });
    });
  }

  private finalize(backend: Registration[]): void {
    if (backend.length === 0) {
      // Aucune inscription réelle → afficher statiques
      this.registrations = [...this.staticData];
    } else {
      // Mélanger : données réelles EN PREMIER, statiques marquées à la fin
      this.registrations = [
        ...backend,
        ...this.staticData
      ];
    }
    this.isLoading = false;
  }

  private mapReg(r: ApiRegistration, evt: ApiEvent): Registration {
    const name = r.participant?.fullName || r.participant?.email || 'Inconnu';
    const words = name.trim().split(' ');
    const initials = words.length >= 2
      ? words[0][0] + words[1][0]
      : name.substring(0, 2).toUpperCase();

    const apiStatus = r.status?.toLowerCase();
    const status: 'pending' | 'approved' | 'rejected' =
      apiStatus === 'confirmed' ? 'approved' :
      apiStatus === 'cancelled' ? 'rejected' : 'pending';

    return {
      id: r.id,
      initials: initials.toUpperCase(),
      name,
      bib: r.bibNumber ? `#${r.bibNumber}` : '—',
      event: evt.title,
      eventId: evt.id,
      date: new Date(evt.dateTime).toLocaleDateString('fr-FR', { day: '2-digit', month: 'short', year: 'numeric' }),
      color: this.colors[r.id % this.colors.length],
      status,
      isStatic: false
    };
  }

  get filteredRegistrations(): Registration[] {
    return this.registrations.filter(r => {
      const q = this.searchQuery.toLowerCase();
      const matchSearch = !this.searchQuery || r.name.toLowerCase().includes(q);
      const matchStatus = !this.filterStatus || r.status === this.filterStatus;
      const matchEvent  = !this.filterEvent  || r.event === this.filterEvent;
      return matchSearch && matchStatus && matchEvent;
    });
  }

  get pendingCount(): number {
    return this.registrations.filter(r => r.status === 'pending').length;
  }

  get uniqueEvents(): string[] {
    return [...new Set(this.registrations.map(r => r.event))];
  }

  openModal(mode: 'approve' | 'reject', registration: Registration): void {
    this.modalMode            = mode;
    this.selectedRegistration = registration;
    this.modalOpen            = true;
    this.errorMessage         = '';
  }

  closeModal(): void {
    this.modalOpen            = false;
    this.modalMode            = null;
    this.selectedRegistration = null;
  }

  confirmAction(): void {
    if (!this.selectedRegistration || !this.modalMode) return;

    // Donnée statique → mise à jour locale uniquement
    if (this.selectedRegistration.isStatic || this.selectedRegistration.id < 0) {
      this.selectedRegistration.status = this.modalMode === 'approve' ? 'approved' : 'rejected';
      this.closeModal();
      return;
    }

    this.isSaving = true;

    if (this.modalMode === 'approve') {
      this.regService.confirm(this.selectedRegistration.id).subscribe({
        next: () => {
          this.selectedRegistration!.status = 'approved';
          this.isSaving = false;
          this.closeModal();
        },
        error: () => {
          this.isSaving = false;
          this.errorMessage = 'Erreur lors de la confirmation';
        }
      });
    } else {
      this.regService.delete(this.selectedRegistration.id).subscribe({
        next: () => {
          this.registrations = this.registrations.filter(r => r !== this.selectedRegistration);
          this.isSaving = false;
          this.closeModal();
        },
        error: () => {
          this.isSaving = false;
          this.errorMessage = 'Erreur lors du refus';
        }
      });
    }
  }
}
