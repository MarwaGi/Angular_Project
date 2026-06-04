import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';

import { RegisterComponent } from './pages/register/register.component';
import { LoginComponent } from './pages/login/login.component';
import { HomeComponent } from './pages/home/home.component';
import { AdminLayoutComponent } from './pages/admin/layout/admin-layout.component';
import { DashboardComponent } from './pages/admin/dashboard/dashboard.component';
import { AdminEventsComponent } from './pages/admin/events/events.component';
import { AdminUsersComponent } from './pages/admin/users/users.component';
import { AdminRegistrationsComponent } from './pages/admin/registrations/registrations.component';
import { AdminResultsComponent } from './pages/admin/results/results.component';

const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  { path: 'register', component: RegisterComponent },
  { path: 'login',    component: LoginComponent },
  { path: 'home',     component: HomeComponent },
  {
    path: 'admin',
    component: AdminLayoutComponent,
    children: [
      { path: '',             redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard',    component: DashboardComponent },
      { path: 'events',       component: AdminEventsComponent },
      { path: 'users',        component: AdminUsersComponent },
      { path: 'registrations',component: AdminRegistrationsComponent },
      { path: 'results',      component: AdminResultsComponent },
    ]
  },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule { }
