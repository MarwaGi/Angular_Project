import { Component, OnInit } from '@angular/core';
import { EventService, ApiEvent } from '../../../services/event.service';
import { environment } from '../../../../environments/environment';

@Component({
  selector: 'app-admin-events',
  templateUrl: './events.component.html',
  styleUrls: ['./events.component.css']
})
export class AdminEventsComponent implements OnInit {

  isLoading = false;
  isSaving  = false;
  errorMessage = '';

  modalOpen = false;
  modalMode: 'create' | 'edit' | 'delete' | null = null;
  selectedEvent: ApiEvent | null = null;
  posterPreview: string | null = null;
  posterFile: File | null = null;

  // Search & filter
  searchQuery  = '';
  filterType   = '';
  filterStatus = '';

  // Form fields
  formTitle       = '';
  formDescription = '';
  formType        = 'Marathon';
  formDate        = '';   // format datetime-local : "2027-09-15T10:00"
  formLocation    = '';
  formDistanceKm  = 10;

  events: ApiEvent[] = [];

  readonly apiBase = environment.apiUrl.replace('/api', '');

  constructor(private eventService: EventService) {}

  ngOnInit(): void {
    this.loadEvents();
  }

  loadEvents(): void {
    this.isLoading = true;
    this.errorMessage = '';
    this.eventService.getAll().subscribe({
      next: data => {
        this.events = data;
        this.isLoading = false;
      },
      error: err => {
        this.isLoading = false;
        this.errorMessage = 'Impossible de charger les événements';
        console.error(err);
      }
    });
  }

  // Résoudre l'URL du poster
  posterUrl(poster: string | null): string {
    if (!poster) return 'https://images.unsplash.com/photo-1461896836934-ffe607ba8211?w=800&q=80';
    if (poster.startsWith('http')) return poster;
    return `${this.apiBase}${poster}`;
  }

  // Statut calculé depuis la date
  eventStatus(e: ApiEvent): string {
    const now = new Date();
    const dt  = new Date(e.dateTime);
    if (e.hasResults || dt < now) return 'finished';
    const diffDays = (dt.getTime() - now.getTime()) / (1000 * 60 * 60 * 24);
    return diffDays > 30 ? 'upcoming' : 'active';
  }

  eventStatusLabel(e: ApiEvent): string {
    const s = this.eventStatus(e);
    return s === 'active' ? 'Actif' : s === 'upcoming' ? 'À venir' : 'Terminé';
  }

  formatDate(iso: string): string {
    if (!iso) return '';
    const d = new Date(iso);
    if (isNaN(d.getTime())) return iso;
    return d.toLocaleDateString('fr-FR', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' });
  }

  get filteredEvents(): ApiEvent[] {
    return this.events.filter(e => {
      const matchSearch = !this.searchQuery || e.title.toLowerCase().includes(this.searchQuery.toLowerCase());
      const matchType   = !this.filterType   || e.type === this.filterType;
      const matchStatus = !this.filterStatus || this.eventStatus(e) === this.filterStatus;
      return matchSearch && matchType && matchStatus;
    });
  }

  get modalTitle(): string {
    return this.modalMode === 'edit'   ? "Modifier l'événement"
         : this.modalMode === 'delete' ? "Supprimer l'événement"
         : "Créer un événement";
  }

  get modalSubtitle(): string {
    return this.modalMode === 'edit'   ? "Modifiez les informations et l'affiche."
         : this.modalMode === 'delete' ? "Cette action est irréversible."
         : "Remplissez les informations et ajoutez une affiche.";
  }

  openCreate(): void {
    this.selectedEvent  = null;
    this.posterPreview  = null;
    this.posterFile     = null;
    this.formTitle      = '';
    this.formDescription = '';
    this.formType       = 'Marathon';
    this.formDate       = '';
    this.formLocation   = '';
    this.formDistanceKm = 10;
    this.errorMessage   = '';
    this.modalMode = 'create';
    this.modalOpen = true;
  }

  openEdit(e: ApiEvent): void {
    this.selectedEvent  = e;
    this.posterPreview  = this.posterUrl(e.poster);
    this.posterFile     = null;
    this.formTitle      = e.title;
    this.formDescription = e.description || '';
    this.formType       = e.type || 'Marathon';
    // Convertir la date ISO en format datetime-local (sans secondes)
    this.formDate       = e.dateTime ? e.dateTime.substring(0, 16) : '';
    this.formLocation   = e.location || '';
    this.formDistanceKm = e.distanceKm;
    this.errorMessage   = '';
    this.modalMode = 'edit';
    this.modalOpen = true;
  }

  openDelete(e: ApiEvent): void {
    this.selectedEvent = e;
    this.posterPreview = null;
    this.errorMessage  = '';
    this.modalMode = 'delete';
    this.modalOpen = true;
  }

  closeModal(): void {
    this.modalOpen     = false;
    this.modalMode     = null;
    this.selectedEvent = null;
    this.posterPreview = null;
    this.posterFile    = null;
  }

  submitModal(): void {
    if (this.modalMode === 'create') {
      this.doCreate();
    } else if (this.modalMode === 'edit') {
      this.doUpdate();
    } else if (this.modalMode === 'delete') {
      this.doDelete();
    }
  }

  private doCreate(): void {
    if (!this.formTitle.trim() || !this.formDate) {
      this.errorMessage = 'Le titre et la date sont obligatoires.';
      return;
    }
    this.isSaving = true;
    this.errorMessage = '';

    const fd = this.eventService.buildFormData({
      title:       this.formTitle,
      description: this.formDescription,
      type:        this.formType,
      dateTime:    this.formDate,
      location:    this.formLocation,
      distanceKm:  this.formDistanceKm,
      posterFile:  this.posterFile
    });

    this.eventService.create(fd).subscribe({
      next: () => {
        this.isSaving = false;
        this.closeModal();
        this.loadEvents();
      },
      error: err => {
        this.isSaving = false;
        this.errorMessage = err?.error || "Erreur lors de la création de l'événement";
      }
    });
  }

  private doUpdate(): void {
    if (!this.selectedEvent) return;
    this.isSaving = true;
    this.errorMessage = '';

    const fd = this.eventService.buildFormData({
      title:       this.formTitle,
      description: this.formDescription,
      type:        this.formType,
      dateTime:    this.formDate,
      location:    this.formLocation,
      distanceKm:  this.formDistanceKm,
      posterFile:  this.posterFile
    });

    this.eventService.update(this.selectedEvent.id, fd).subscribe({
      next: () => {
        this.isSaving = false;
        this.closeModal();
        this.loadEvents();
      },
      error: err => {
        this.isSaving = false;
        this.errorMessage = err?.error || "Erreur lors de la mise à jour de l'événement";
      }
    });
  }

  private doDelete(): void {
    if (!this.selectedEvent) return;
    this.isSaving = true;
    this.errorMessage = '';

    this.eventService.delete(this.selectedEvent.id).subscribe({
      next: () => {
        this.isSaving = false;
        this.closeModal();
        this.loadEvents();
      },
      error: err => {
        this.isSaving = false;
        this.errorMessage = err?.error || "Erreur lors de la suppression de l'événement";
      }
    });
  }

  onPosterChange(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    this.posterFile = file;
    const reader = new FileReader();
    reader.onload = (e) => {
      this.posterPreview = e.target?.result as string;
    };
    reader.readAsDataURL(file);
  }
}
