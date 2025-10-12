import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Document } from '../models/document.model';

@Injectable({
  providedIn: 'root'
})
export class DocumentService {
  private baseUrl = 'http://localhost:8080/api'; // REST-API-Port aus docker-compose

  constructor(private http: HttpClient) { }

  getDocuments() {
    return this.http.get<Document[]>(`${this.baseUrl}/Documents`);
  }

  getDocument(id: string) {
    return this.http.get<Document>(`${this.baseUrl}/Documents/${id}`);
  }

  uploadDocument(file: File, title?: string) {
    const formData = new FormData();
    formData.append('File', file); // "File" muss exakt so heißen wie im Controller
    if (title) formData.append('Title', title);

    return this.http.post<Document>(`${this.baseUrl}/Documents`, formData);
  }


  deleteDocument(id: string) {
    return this.http.delete(`${this.baseUrl}/Documents/${id}`);
  }

}
