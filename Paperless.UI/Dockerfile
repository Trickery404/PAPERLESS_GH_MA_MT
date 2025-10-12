# Stage 1: Build the Angular app
FROM node:22-alpine AS build

# Arbeitsverzeichnis
WORKDIR /app

# Package-Dateien kopieren und Dependencies installieren
COPY package*.json ./
RUN npm ci

# Restliche App-Dateien kopieren
COPY . .

# Production Build erstellen
# Output-Pfad: dist/paperless-ui (Name aus angular.json "outputPath")
RUN npm run build -- --configuration production

# Stage 2: Serve with nginx
FROM nginx:stable-alpine

# Optional: Custom nginx configuration für SPA-Fallback
# Falls du keine eigene brauchst, kannst du diesen Schritt weglassen
COPY nginx.conf /etc/nginx/conf.d/default.conf

# Die gebauten Dateien kopieren
# Hier den Output-Pfad anpassen, falls angular.json anders heißt
COPY --from=build /app/dist/paperless-ui/browser /usr/share/nginx/html

# Port freigeben
EXPOSE 80

# Nginx im Vordergrund starten
CMD ["nginx", "-g", "daemon off;"]
