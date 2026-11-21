/// <reference types="vite/client" />

interface ImportMetaEnv {
    /** Публичный базовый URL бэкенда Quest.Api, напр. https://api.example.com */
    readonly VITE_API_URL?: string;
}

interface ImportMeta {
    readonly env: ImportMetaEnv;
}