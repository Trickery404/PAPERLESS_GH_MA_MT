import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { bootstrapApplication } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { HttpClientModule } from '@angular/common/http';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet],
  templateUrl: './app.html',
  styleUrls: ['./app.css']   // <-- Korrektur: styleUrls, nicht styleUrl
})
export class App {
  protected readonly title = signal('paperless-ui');
}

// Bootstrapping der Root-Komponente
bootstrapApplication(App, {
  providers: [
    provideRouter([]),  // deine Routen
    HttpClientModule    // <- für ApiService nötig
  ]
});
