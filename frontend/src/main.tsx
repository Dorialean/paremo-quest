import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import bridge from '@vkontakte/vk-bridge';
import App from './App';

// Подготавливаем VK Bridge (VKWebAppInit вызывается также в AuthProvider).
bridge.send('VKWebAppInit');

const rootElement = document.getElementById('root');
if (!rootElement) {
    throw new Error('Root element #root not found');
}

createRoot(rootElement).render(
    <StrictMode>
        <App />
    </StrictMode>,
);