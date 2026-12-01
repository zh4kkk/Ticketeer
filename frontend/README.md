# Frontend Ticketeer

Vue 3 SPA для ролей кассира и администратора. Общие инструкции запуска и проверки находятся в [корневом README](../README.md), фактические API-контракты — в [docs/api.md](../docs/api.md).

Локальный Vite-сервер использует относительные запросы `/api` и proxy на `http://localhost:5046`. Для production собранные статические файлы требуют SPA history fallback и reverse proxy для `/api`.
