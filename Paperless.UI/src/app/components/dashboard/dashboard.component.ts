import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatCardModule } from '@angular/material/card';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';

import { DocumentService } from '../../services/document.service';
import { Document } from '../../models/document.model';
import { UploadDialogComponent } from '../upload-dialog/upload-dialog.component';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatToolbarModule,
    MatButtonModule,
    MatIconModule,
    MatListModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatCardModule,
    MatSnackBarModule
  ],
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css']
})
export class DashboardComponent implements OnInit {
  documents: Document[] = [];
  loading = true;
  searchTerm = '';

  constructor(
    private documentService: DocumentService,
    private router: Router,
    private dialog: MatDialog,
    private snackBar: MatSnackBar
  ) { }

  // On component initialization, load the initial list of documents.
  ngOnInit() {
    this.loadDocuments();
  }

  // Fetches the list of documents from the service and handles the loading state.
  //loadDocuments() {
  //  this.loading = true;
  //  this.documentService.getDocuments().subscribe({
  //    next: (docs) => {
  //      this.documents = docs;
  //      this.loading = false;
  //    },
  //    error: () => (this.loading = false) // Ensure loading is turned off on error.
  //  });
  //}

  // Filters the displayed documents based on the search term (client-side).
  search() {
    // Wir rufen IMMER das Backend auf, egal ob Suchbegriff leer oder voll.
    // Das Backend entscheidet dann (Alles holen vs. Suchen).
    this.loading = true;
    this.documentService.getDocuments(this.searchTerm).subscribe({
      next: (docs) => {
        this.documents = docs;
        this.loading = false;
      },
      error: () => (this.loading = false)
    });
  }

  // loadDocuments kann einfach search() aufrufen (mit leerem Term)
  loadDocuments() {
    this.searchTerm = ''; // Reset bei komplettem Reload
    this.search();
  }

  // Navigates to the detail view for the selected document.
  openDocument(id: string) {
    this.router.navigate(['/documents', id]);
  }

  // Deletes a document and reloads the list to reflect the change.
  deleteDocument(id: string) {
    if (confirm('Möchten Sie dieses Dokument wirklich löschen?')) { // Simple Sicherheitsabfrage
      this.documentService.deleteDocument(id).subscribe({
        next: () => {
          this.loadDocuments();
          this.showToast('Dokument gelöscht', 'OK');
        },
        error: () => this.showToast('Fehler beim Löschen', 'Fehler')
      });
    }
  }

  // Opens the material dialog for uploading new documents.
  openUploadDialog() {
    const dialogRef = this.dialog.open(UploadDialogComponent, {
      width: '500px',      // Breiter machen
      maxWidth: '95vw',    // Auf Handys nicht breiter als der Screen
      maxHeight: '90vh',   // Damit er auf kleinen Screens scrollbar bleibt, aber nicht abgeschnitten wird
      autoFocus: false     // Verhindert, dass der erste Button sofort fokussiert wird
    });

    // After the dialog closes, reload the documents if an upload was successful.
    dialogRef.afterClosed().subscribe(result => {
      if (result) {
        this.loadDocuments();
        this.showToast('Upload gestartet! Verarbeitung läuft im Hintergrund...', 'Super');
      }
    });
  }

  private showToast(message: string, action: string) {
    this.snackBar.open(message, action, {
      duration: 3000, // 3 Sekunden sichtbar
      horizontalPosition: 'end', // Unten rechts
      verticalPosition: 'bottom'
    });
  }
}
