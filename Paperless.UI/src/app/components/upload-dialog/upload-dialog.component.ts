import { Component } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import { FormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { CommonModule } from '@angular/common';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatIconModule } from '@angular/material/icon'; // Wichtig für Icons
import { DocumentService } from '../../services/document.service';

@Component({
  selector: 'app-upload-dialog',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatProgressBarModule,
    MatIconModule
  ],
  template: `
    <div class="dialog-content">
      <div class="dialog-header">
        <h2>Neues Dokument</h2>
        <button mat-icon-button (click)="close()" tabindex="-1">
          <mat-icon>close</mat-icon>
        </button>
      </div>

      <!-- Fehleranzeige -->
      <div *ngIf="errorMessage" class="error-banner">
        <mat-icon>error</mat-icon>
        <span>{{ errorMessage }}</span>
      </div>

      <!-- Formular -->
      <div class="form-body">
        <mat-form-field appearance="outline" class="full-width">
          <mat-label>Dokumenten Titel</mat-label>
          <input matInput [(ngModel)]="title" placeholder="z.B. Rechnung Telekom">
          <mat-icon matSuffix>edit</mat-icon>
        </mat-form-field>

        <!-- Die Dropzone -->
        <div class="upload-zone" [class.has-file]="!!file" (click)="fileInput.click()">
          <input type="file" #fileInput (change)="onFileSelected($event)" style="display: none;" accept="application/pdf" />
          
          <!-- Zustand: Keine Datei -->
          <div class="upload-placeholder" *ngIf="!file">
            <div class="icon-circle">
              <mat-icon>cloud_upload</mat-icon>
            </div>
            <p class="primary-text">Klicken zum Auswählen</p>
            <p class="secondary-text">Nur PDF Dateien (Max 10MB)</p>
          </div>

          <!-- Zustand: Datei ausgewählt -->
          <div class="file-preview" *ngIf="file">
            <mat-icon class="pdf-icon">description</mat-icon>
            <div class="file-info">
              <span class="file-name">{{ file.name }}</span>
              <span class="file-size">{{ (file.size / 1024 / 1024) | number:'1.2-2' }} MB</span>
            </div>
            <button mat-icon-button color="warn" (click)="removeFile($event)">
              <mat-icon>delete</mat-icon>
            </button>
          </div>
        </div>

        <mat-progress-bar *ngIf="isUploading" mode="indeterminate" class="progress-bar"></mat-progress-bar>
      </div>

      <div class="dialog-actions">
        <button mat-button (click)="close()" [disabled]="isUploading">Abbrechen</button>
        <button mat-flat-button color="primary" (click)="upload()" [disabled]="isUploading || !file">
          {{ isUploading ? 'Lädt hoch...' : 'Hochladen' }}
        </button>
      </div>
    </div>
  `,
  styles: [`
    /* Box Sizing Fix gegen Scrollbars */
    :host {
      display: block;
      box-sizing: border-box;
    }

    /* Layout Container */
    .dialog-content {
      padding: 24px;
      background: white;
    }

    .dialog-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 20px;
    }

    h2 {
      margin: 0;
      font-size: 1.5rem;
      color: #1e293b;
      font-weight: 600;
    }

    /* Error Banner */
    .error-banner {
      background-color: #fee2e2;
      color: #ef4444;
      padding: 12px;
      border-radius: 8px;
      display: flex;
      align-items: center;
      gap: 8px;
      margin-bottom: 16px;
      font-size: 0.9rem;
    }

    .full-width {
      width: 100%;
      margin-bottom: 16px;
    }

    /* Upload Zone Styles */
    .upload-zone {
      border: 2px dashed #cbd5e1;
      border-radius: 12px;
      padding: 24px;
      text-align: center;
      cursor: pointer;
      transition: all 0.2s ease;
      background-color: #f8fafc;
      margin-bottom: 24px;
    }

    .upload-zone:hover {
      border-color: #3b82f6;
      background-color: #eff6ff;
    }

    .upload-zone.has-file {
      border-style: solid;
      border-color: #e2e8f0;
      padding: 16px;
      background: white;
    }

    /* Placeholder Styles */
    .icon-circle {
      background: #e0f2fe;
      color: #0284c7;
      width: 48px;
      height: 48px;
      border-radius: 50%;
      display: flex;
      align-items: center;
      justify-content: center;
      margin: 0 auto 12px auto;
    }

    .primary-text {
      font-weight: 500;
      color: #334155;
      margin: 0 0 4px 0;
    }

    .secondary-text {
      font-size: 0.85rem;
      color: #94a3b8;
      margin: 0;
    }

    /* File Preview Styles */
    .file-preview {
      display: flex;
      align-items: center;
      gap: 12px;
      text-align: left;
    }

    .pdf-icon {
      color: #ef4444;
      font-size: 32px;
      width: 32px;
      height: 32px;
    }

    .file-info {
      flex: 1;
      display: flex;
      flex-direction: column;
    }

    .file-name {
      font-weight: 500;
      color: #1e293b;
    }

    .file-size {
      font-size: 0.8rem;
      color: #64748b;
    }

    /* Actions */
    .dialog-actions {
      display: flex;
      justify-content: flex-end;
      gap: 12px;
      padding-top: 8px;
    }

    .progress-bar {
      margin-bottom: 16px;
    }
  `]
})
export class UploadDialogComponent {
  title = '';
  file?: File;
  isUploading = false;
  errorMessage: string | null = null;

  constructor(
    private dialogRef: MatDialogRef<UploadDialogComponent>,
    private documentService: DocumentService
  ) { }

  onFileSelected(event: any) {
    const selectedFile = event.target.files[0];
    if (selectedFile) {
      if (selectedFile.type !== 'application/pdf') {
        this.errorMessage = 'Nur PDF-Dateien erlaubt!';
        this.file = undefined;
        return;
      }
      this.errorMessage = null;
      this.file = selectedFile;
    }
  }

  removeFile(event: Event) {
    event.stopPropagation(); // Verhindert Klick auf Dropzone
    this.file = undefined;
    this.errorMessage = null;
  }

  upload() {
    if (!this.file) return;

    this.isUploading = true;
    this.documentService.uploadDocument(this.file, this.title).subscribe({
      next: () => {
        this.isUploading = false;
        this.dialogRef.close(true);
      },
      error: (err) => {
        console.error(err);
        this.errorMessage = 'Upload fehlgeschlagen.';
        this.isUploading = false;
      }
    });
  }

  close() {
    this.dialogRef.close();
  }
}
