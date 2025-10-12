import { Routes } from '@angular/router';
import { DashboardComponent } from './components/dashboard/dashboard.component';
import { DocumentDetailComponent } from './components/document-detail/document-detail.component';

export const routes: Routes = [
  { path: '', component: DashboardComponent },
  { path: 'Documents/:id', component: DocumentDetailComponent },
  { path: '**', redirectTo: '' }
];
