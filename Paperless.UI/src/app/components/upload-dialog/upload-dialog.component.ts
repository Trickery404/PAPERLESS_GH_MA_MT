import { Component } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import { FormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-upload-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <h2>📤 Dokument hochladen</h2>

    <mat-form-field appearance="outline" class="w-full">
      <mat-label>Titel</mat-label>
      <input matInput [(ngModel)]="title" placeholder="Titel des Dokuments">
    </mat-form-field>

    <input type="file" (change)="onFileSelected($event)" />

    <div class="mt-4">
      <button mat-raised-button color="primary" (click)="upload()">Hochladen</button>
      <button mat-button (click)="close()">Abbrechen</button>
    </div>
  `
})
export class UploadDialogComponent {
  title = '';
  file?: File;

  constructor(private dialogRef: MatDialogRef<UploadDialogComponent>) { }

  onFileSelected(event: any) {
    this.file = event.target.files[0];
  }

  upload() {
    if (!this.file) return;
    this.dialogRef.close({ title: this.title, file: this.file });
  }

  close() {
    this.dialogRef.close();
  }
}
