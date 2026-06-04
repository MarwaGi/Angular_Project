import { Component, AfterViewInit, ViewChild, ElementRef } from '@angular/core';
import { Chart, registerables } from 'chart.js';
import { forkJoin } from 'rxjs';
import { catchError, of } from 'rxjs';
import { AuthService } from '../../../services/auth.service';
import { EventService, ApiEvent } from '../../../services/event.service';
import { ResultService, ApiResult } from '../../../services/result.service';
Chart.register(...registerables);

interface RecentEvent {
  title: string; type: string; date: string;
  status: string; statusLabel: string;
}

@Component({
  selector: 'app-dashboard',
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css']
})
export class DashboardComponent implements AfterViewInit {

  @ViewChild('barChart') barRef!: ElementRef<HTMLCanvasElement>;
  @ViewChild('pieChart') pieRef!: ElementRef<HTMLCanvasElement>;

  kpis = [
    { icon: 'calendar', value: 0,  label: 'Événements',  trend: '',  color: '#FF6B35', bg: 'rgba(255,107,53,0.12)' },
    { icon: 'users',    value: 0,  label: 'Utilisateurs', trend: '',  color: '#004E89', bg: 'rgba(0,78,137,0.10)'   },
    { icon: 'results',  value: 0,  label: 'Résultats',    trend: '',  color: '#1A659E', bg: 'rgba(26,101,158,0.10)' },
    { icon: 'person',   value: 0,  label: 'Inscrits',     trend: '',  color: '#F7C59F', bg: 'rgba(247,197,159,0.25)'},
  ];

  pieLegend = [
    { label: 'Marathon',      color: '#FF6B35', value: 0 },
    { label: 'Trail',         color: '#1A659E', value: 0 },
    { label: 'Course 10km',   color: '#004E89', value: 0 },
    { label: 'Semi-marathon', color: '#4CAF50', value: 0 },
    { label: 'Autres',        color: '#9E9E9E', value: 0 },
  ];

  recentEvents: RecentEvent[] = [
    { title: 'Marathon Tunis 2026',    type: 'Marathon',      date: '15 Sep 2026', status: 'active',   statusLabel: 'Actif'   },
    { title: 'Trail Bizerte',          type: 'Trail',         date: '22 Oct 2026', status: 'active',   statusLabel: 'Actif'   },
    { title: 'Course 10km Sfax',       type: 'Course 10km',   date: '05 Nov 2026', status: 'active',   statusLabel: 'Actif'   },
    { title: 'Semi-Marathon Sousse',   type: 'Semi-marathon', date: '12 Jan 2027', status: 'upcoming', statusLabel: 'À venir' },
    { title: 'Marathon Monastir 2026', type: 'Marathon',      date: '10 Mar 2026', status: 'finished', statusLabel: 'Terminé' },
  ];

  private barChart: Chart | null = null;
  private pieChart: Chart | null = null;

  constructor(
    private authService: AuthService,
    private eventService: EventService,
    private resultService: ResultService
  ) {}

  ngAfterViewInit(): void {
    this.buildBar([4, 7, 6, 10, 12, 9]);
    this.buildPie([33, 25, 25, 17, 0]);
    this.loadData();
  }

  private loadData(): void {
    forkJoin({
      events:  this.eventService.getAll().pipe(catchError(() => of([] as ApiEvent[]))),
      users:   this.authService.getUsers().pipe(catchError(() => of([]))),
      results: this.resultService.getAll().pipe(catchError(() => of([] as ApiResult[])))
    }).subscribe(({ events, users, results }) => {

      const now = new Date();

      // KPIs dynamiques (backend) + fallback statique si vide
      const evtCount  = events.length  || 6;
      const usrCount  = users.length   || 24;
      const resCount  = results.length || 9;
      const inscrits  = events.reduce((s, e) => s + (e.participantsCount || 0), 0) || 48;

      this.kpis[0].value = evtCount;
      this.kpis[1].value = usrCount;
      this.kpis[2].value = resCount;
      this.kpis[3].value = inscrits;

      // Événements récents dynamiques (5 derniers) ou fallback statique
      if (events.length > 0) {
        this.recentEvents = events
          .slice()
          .sort((a, b) => new Date(b.dateTime).getTime() - new Date(a.dateTime).getTime())
          .slice(0, 6)
          .map(e => {
            const dt = new Date(e.dateTime);
            const isPast = dt < now;
            const diffDays = (dt.getTime() - now.getTime()) / (1000 * 60 * 60 * 24);
            const status = isPast ? 'finished' : diffDays > 30 ? 'upcoming' : 'active';
            return {
              title: e.title,
              type: e.type || 'Course',
              date: dt.toLocaleDateString('fr-FR', { day: '2-digit', month: 'short', year: 'numeric' }),
              status,
              statusLabel: status === 'active' ? 'Actif' : status === 'upcoming' ? 'À venir' : 'Terminé'
            };
          });
      }

      // Pie chart — répartition des types d'événements
      if (events.length > 0) {
        const types = ['Marathon', 'Trail', 'Course 10km', 'Semi-marathon'];
        const counts = types.map(t => events.filter(e => e.type === t).length);
        const others = events.filter(e => !types.includes(e.type || '')).length;
        const total  = events.length;
        const pcts = [...counts, others].map(c => Math.round((c / total) * 100));
        this.pieLegend.forEach((l, i) => l.value = pcts[i] || 0);
        this.updatePieChart(pcts);
      }

      // Bar chart — inscriptions par mois (depuis participantsCount des événements)
      if (events.length > 0) {
        const months = ['Jan', 'Fév', 'Mar', 'Avr', 'Mai', 'Juin', 'Juil', 'Aoû', 'Sep', 'Oct', 'Nov', 'Déc'];
        const monthData = new Array(12).fill(0);
        events.forEach(e => {
          const m = new Date(e.dateTime).getMonth();
          monthData[m] += e.participantsCount || 0;
        });
        // Garder les 6 mois avec le plus d'activité ou les 6 premiers
        const labels = months.slice(0, 6);
        const data   = monthData.slice(0, 6);
        this.updateBarChart(labels, data);
      }
    });
  }

  private buildBar(data: number[]): void {
    this.barChart = new Chart(this.barRef.nativeElement, {
      type: 'bar',
      data: {
        labels: ['Jan', 'Fév', 'Mar', 'Avr', 'Mai', 'Juin'],
        datasets: [{
          label: 'Inscriptions',
          data,
          backgroundColor: 'rgba(0,78,137,0.82)',
          borderRadius: 8, borderSkipped: false
        }]
      },
      options: {
        responsive: true, maintainAspectRatio: false,
        plugins: { legend: { display: false } },
        scales: {
          x: { grid: { display: false }, ticks: { font: { family: 'Inter', size: 12 }, color: '#96afc2' } },
          y: { beginAtZero: true, grid: { color: 'rgba(0,0,0,0.05)' }, ticks: { font: { family: 'Inter', size: 12 }, color: '#96afc2' } }
        }
      }
    });
  }

  private buildPie(data: number[]): void {
    this.pieChart = new Chart(this.pieRef.nativeElement, {
      type: 'doughnut',
      data: {
        labels: this.pieLegend.map(l => l.label),
        datasets: [{
          data,
          backgroundColor: this.pieLegend.map(l => l.color),
          borderWidth: 3, borderColor: '#fff', hoverOffset: 6
        }]
      },
      options: {
        responsive: true, maintainAspectRatio: false, cutout: '62%',
        plugins: {
          legend: { display: false },
          tooltip: { callbacks: { label: (c) => ` ${c.label}: ${c.parsed}%` } }
        }
      }
    });
  }

  private updateBarChart(labels: string[], data: number[]): void {
    if (!this.barChart) return;
    this.barChart.data.labels = labels;
    this.barChart.data.datasets[0].data = data;
    this.barChart.update();
  }

  private updatePieChart(data: number[]): void {
    if (!this.pieChart) return;
    this.pieChart.data.datasets[0].data = data;
    this.pieChart.update();
  }
}
