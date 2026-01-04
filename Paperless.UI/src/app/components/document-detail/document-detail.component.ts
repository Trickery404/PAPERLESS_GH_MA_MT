import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { DocumentService } from '../../services/document.service';
import { Document } from '../../models/document.model';
import { CommonModule, DatePipe } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTabsModule } from '@angular/material/tabs';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { MatChipsModule } from '@angular/material/chips'; 

@Component({
  selector: 'app-document-detail',
  standalone: true,
  imports: [
    CommonModule,
    RouterLink,
    MatCardModule,
    MatProgressSpinnerModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatTabsModule
  ],
  templateUrl: './document-detail.component.html',
  styleUrls: ['./document-detail.component.css']
})
export class DocumentDetailComponent implements OnInit {
  // Holds the document to display, can be null initially or on error.
  document: Document | null = null;
  // Controls the visibility of the loading spinner.
  loading = true;
  // Holds an error message to display to the user.
  error: string | null = null;
  pdfUrl: SafeResourceUrl | null = null;

  constructor(
    private route: ActivatedRoute,
    private documentService: DocumentService,
    private sanitizer: DomSanitizer
  ) { }

  ngOnInit() {
    // Get the document ID from the current URL route parameters.
    const id = this.route.snapshot.paramMap.get('id');

    if (id) {
      const rawUrl = this.documentService.getDocumentUrl(id);
      this.pdfUrl = this.sanitizer.bypassSecurityTrustResourceUrl(rawUrl);

      this.documentService.getDocument(id).subscribe({
        next: (doc) => {
          this.document = doc;
          this.loading = false;
        },
        error: (err) => {
          console.error('Fehler beim Laden des Dokuments:', err);
          this.error = 'Das Dokument konnte nicht geladen werden. Bitte versuchen Sie es später erneut.';
          this.loading = false;
        }
      });
    } else {
      // Handle the case where no ID is present in the URL.
      this.error = 'Keine Dokumenten-ID in der URL gefunden.';
      this.loading = false;
    }
  }
}
