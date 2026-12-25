import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// Aspire passes the API's address through service discovery (see AppHost.cs).
const apiUrl = process.env.services__api__https__0 ?? process.env.services__api__http__0;

export default defineConfig({
  plugins: [react()],
  server: {
    port: Number(process.env.PORT ?? 5173),
    strictPort: true,
    // The browser only talks to Vite, so the API's auth cookie stays same-origin (SameSite=Strict).
    proxy: apiUrl
      ? {
          // Development only: Node doesn't trust the .NET dev certificate.
          '/api': { target: apiUrl, changeOrigin: true, secure: false },
        }
      : undefined,
  },
});
