import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Document } from '../models/document.model';

// Service responsible for all document-related API communications.
@Injectable({
  providedIn: 'root'
})
  // The base URL for the REST API. Ideally, this should come from the environment files.
export class DocumentService {
  private baseUrl = 'http://localhost:8080/api';

  constructor(private http: HttpClient) { }

  // Fetches all documents from the API.
  getDocuments(searchTerm?: string) {
    let url = `${this.baseUrl}/Documents`;
    if (searchTerm) {
      url += `?search=${encodeURIComponent(searchTerm)}`;
    }
    return this.http.get<Document[]>(url);
  }

  // Fetches a single document by its ID.
  getDocument(id: string) {
    return this.http.get<Document>(`${this.baseUrl}/Documents/${id}`);
  }

  // Uploads a file to create a new document.
  uploadDocument(file: File, title?: string) {
    const formData = new FormData();

    // The key 'File' must exactly match the property name in the DocumentUploadRequest class on the ASP.NET Core backend.
    formData.append('File', file);
    if (title) formData.append('Title', title);

    return this.http.post<Document>(`${this.baseUrl}/Documents`, formData);
  }

  // Deletes a document by its ID.
  deleteDocument(id: string) {
    return this.http.delete(`${this.baseUrl}/Documents/${id}`);
  }

  getDocumentUrl(id: string): string {
    return `${this.baseUrl}/Documents/${id}/download`;
  }
}
