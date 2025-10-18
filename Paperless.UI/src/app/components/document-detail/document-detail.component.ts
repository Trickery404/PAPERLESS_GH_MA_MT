import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router'; // RouterLink importieren
import { DocumentService } from '../../services/document.service';
import { Document } from '../../models/document.model';
import { CommonModule, DatePipe } from '@angular/common';
import { MatCardModule } from '@angular/material/card'; // Material Imports für besseres UI
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';

@Component({
  selector: 'app-document-detail',
  standalone: true,
  // Füge die neuen Module zu den Imports hinzu
  imports: [
    CommonModule,
    DatePipe,
    RouterLink,
    MatCardModule,
    MatProgressSpinnerModule,
    MatButtonModule,
    MatIconModule
  ],
  templateUrl: './document-detail.component.html',
  styleUrls: ['./document-detail.component.css']
})
export class DocumentDetailComponent implements OnInit {
  document: Document | null = null; // Besser, um klar zu machen, dass es auch null sein kann
  loading = true; // Variable für die Ladeanzeige
  error: string | null = null; // Variable für Fehlermeldungen

  constructor(private route: ActivatedRoute, private documentService: DocumentService) { }

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id');

    if (id) {
      this.documentService.getDocument(id).subscribe({
        next: (doc) => {
          this.document = doc;
          this.loading = false; // Laden beendet
        },
        error: (err) => {
          console.error('Fehler beim Laden des Dokuments:', err);
          this.error = 'Das Dokument konnte nicht geladen werden. Bitte versuchen Sie es später erneut.';
          this.loading = false; // Laden beendet (mit Fehler)
        }
      });
    } else {
      this.error = 'Keine Dokumenten-ID in der URL gefunden.';
      this.loading = false;
    }
  }
}
