import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// https://vitejs.dev/config/
export default defineConfig({
    plugins: [react()],
    // VK Mini Apps are hosted under a nested path, so bundle relative asset URLs.
    base: './',
    server: {
        host: true,
        port: 5173,
    },
});