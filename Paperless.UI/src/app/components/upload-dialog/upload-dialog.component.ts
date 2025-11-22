import { Component } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import { FormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { CommonModule } from '@angular/common';
import { MatProgressBarModule } from '@angular/material/progress-bar';

import { DocumentService } from '../../services/document.service';

@Component({
  selector: 'app-upload-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatProgressBarModule],
  template: `
    <h2>📤 Dokument hochladen</h2>

    <!-- Zeige Fehler an, wenn kein File ausgewählt wurde -->
    <div *ngIf="uploadAttempted && !file" class="error-message">
      Bitte wählen Sie eine Datei aus.
    </div>
    <div *ngIf="errorMessage" class="error-message">{{ errorMessage }}</div>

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
  uploadAttempted = false; // Tracks if the user has tried to upload, to show validation messages.
  errorMessage: string | null = null;

  constructor(
    private dialogRef: MatDialogRef<UploadDialogComponent>,
    private documentService: DocumentService
  ) { }

  // Handles the file selection from the hidden input field.
  onFileSelected(event: any) {
    const selectedFile = event.target.files[0];
    if (selectedFile) {
      if (selectedFile.type !== 'application/pdf') {
        this.errorMessage = 'Nur PDF-Dateien sind erlaubt!';
        this.file = undefined; // Datei verwerfen
        return;
      }
      this.errorMessage = null; // Fehler zurücksetzen
      this.file = selectedFile;
    }
  }

  // Attempts to upload the selected file.
  upload() {
    this.uploadAttempted = true;
    if (!this.file) {
      console.error('Keine Datei für den Upload ausgewählt.');
      return;
    }

    this.isUploading = true;

    this.documentService.uploadDocument(this.file, this.title).subscribe({
      next: (response) => {
        console.log('Upload erfolgreich', response);
        this.isUploading = false;
        // Close the dialog and return 'true' to signal success to the parent component.
        this.dialogRef.close(true);
      },
      error: (err) => {
        console.error('Upload fehlgeschlagen', err);
        this.isUploading = false;
        // In case of an error, the dialog stays open for the user to try again.
        // A user-facing error message could be added here.
      }
    });
  }

  // Closes the dialog without returning a success signal.
  close() {
    this.dialogRef.close();
  }
}
