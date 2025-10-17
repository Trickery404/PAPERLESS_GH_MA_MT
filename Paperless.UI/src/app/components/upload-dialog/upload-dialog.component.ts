import { Component } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import { FormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { CommonModule } from '@angular/common';
import { MatProgressBarModule } from '@angular/material/progress-bar'; // Import für Ladebalken

// WICHTIG: Importiere den DocumentService
import { DocumentService } from '../../services/document.service';

@Component({
  selector: 'app-upload-dialog',
  standalone: true,
  // Füge MatProgressBarModule zu den Imports hinzu
  imports: [CommonModule, FormsModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatProgressBarModule],
  template: `
    <h2>📤 Dokument hochladen</h2>

    <!-- Zeige Fehler an, wenn kein File ausgewählt wurde -->
    <div *ngIf="uploadAttempted && !file" class="error-message">
      Bitte wählen Sie eine Datei aus.
    </div>

    <mat-form-field appearance="outline" class="w-full">
      <mat-label>Titel (optional)</mat-label>
      <input matInput [(ngModel)]="title" placeholder="Titel des Dokuments">
    </mat-form-field>

    <!-- Klickevent entfernt, um das Label klickbar zu machen -->
    <input type="file" #fileInput (change)="onFileSelected($event)" style="display: none;" />
    <button mat-stroked-button (click)="fileInput.click()">
      <span *ngIf="!file">Datei auswählen...</span>
      <span *ngIf="file">{{ file.name }}</span>
    </button>
    
    <!-- Ladeanzeige während des Uploads -->
    <mat-progress-bar *ngIf="isUploading" mode="indeterminate" class="mt-4"></mat-progress-bar>
    
    <!-- Deaktiviere Buttons während des Uploads -->
    <div class="mt-4">
      <button mat-raised-button color="primary" (click)="upload()" [disabled]="isUploading">Hochladen</button>
      <button mat-button (click)="close()" [disabled]="isUploading">Abbrechen</button>
    </div>
  `,
  // CSS für die Fehlermeldung
  styles: [`
    .error-message {
      color: red;
      margin-bottom: 1rem;
    }
    .w-full {
      width: 100%;
    }
    .mt-4 {
      margin-top: 1rem;
    }
  `]
})
export class UploadDialogComponent {
  title = '';
  file?: File;
  isUploading = false;
  uploadAttempted = false;

  // WICHTIG: Injiziere den DocumentService und MatDialogRef
  constructor(
    private dialogRef: MatDialogRef<UploadDialogComponent>,
    private documentService: DocumentService
  ) { }

  onFileSelected(event: any) {
    const selectedFile = event.target.files[0];
    if (selectedFile) {
      this.file = selectedFile;
    }
  }

  upload() {
    this.uploadAttempted = true; // Markiere, dass der Upload versucht wurde
    if (!this.file) {
      console.error('Keine Datei für den Upload ausgewählt.');
      return;
    }

    this.isUploading = true; // Ladeanzeige starten

    // WICHTIG: Rufe den Service auf, um das Dokument hochzuladen
    this.documentService.uploadDocument(this.file, this.title).subscribe({
      next: (response) => {
        console.log('Upload erfolgreich', response);
        this.isUploading = false;
        // Schließe den Dialog und gib ein "Erfolg"-Signal (true) zurück
        this.dialogRef.close(true);
      },
      error: (err) => {
        console.error('Upload fehlgeschlagen', err);
        this.isUploading = false;
        // Optional: Zeige eine Fehlermeldung im Dialog an
        // Fürs Erste schließen wir den Dialog einfach nicht bei einem Fehler
      }
    });
  }

  close() {
    this.dialogRef.close();
  }
}
