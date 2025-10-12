import { Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { DocumentService } from '../../services/document.service';
import { Document } from '../../models/document.model';
import { CommonModule, DatePipe } from '@angular/common';

@Component({
  selector: 'app-document-detail',
  standalone: true,
  imports: [CommonModule, DatePipe],
  templateUrl: './document-detail.component.html',
  styleUrls: ['./document-detail.component.css']
})
export class DocumentDetailComponent implements OnInit {
  document?: Document;

  constructor(private route: ActivatedRoute, private documentService: DocumentService) { }

  ngOnInit() {
    const id = String(this.route.snapshot.paramMap.get('id'));
    this.documentService.getDocument(id).subscribe((doc) => (this.document = doc));
  }
}
