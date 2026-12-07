# Ticketeer

Ticketeer — веб-приложение для обучения и проверки профессиональных знаний железнодорожных билетных кассиров. Учебные вопросы в демонстрационных данных не являются официальными нормативами РЖД.

## Основные возможности

- вход по JWT для кассира и администратора;
- каталоги тем, вопросов, тренировочных билетов и экзаменов;
- подготовленные и случайные тренировки и экзамены;
- продолжение попыток, история, результаты, личная активность и статистика;
- административное управление кассирами, группами и учебными материалами;
- административная статистика сотрудников и групп и read-only просмотр попыток.

Пользователи не удаляются, администраторы не создаются через пользовательский CRUD. Правила экзамена фиксированы backend: 10 вопросов, 20 минут, не более двух ошибок.

## Технологии

- frontend: Vue 3, TypeScript, Vue Router, Pinia, UnoCSS, Vite;
- backend: ASP.NET Core, .NET 10, EF Core, Npgsql, JWT, BCrypt;
- база данных: PostgreSQL 18.

## Структура

```text
backend/       ASP.NET Core API, модели, сервисы и миграции EF Core
frontend/      Vue SPA
docs/          требования, API и обзор архитектуры
compose.yaml   локальный PostgreSQL
```

## Требования

- .NET SDK 10;
- Node.js `^22.18.0` или `>=24.12.0`;
- pnpm 11.27.0;
- Docker с Compose либо совместимый PostgreSQL.

## Локальный запуск

Запустите PostgreSQL из корня репозитория, не удаляя volume:

```sh
docker compose up -d db
docker compose ps
```

Подготовьте локальную конфигурацию backend. Файл `backend/.env` игнорируется Git; задайте случайный JWT-ключ длиной не менее 32 байт и локальный пароль bootstrap-администратора.

```sh
cp backend/.env.example backend/.env
chmod 600 backend/.env
```

Примените миграции и запустите API:

```sh
dotnet restore backend/backend.csproj
dotnet tool restore --tool-manifest backend/dotnet-tools.json
set -a; source backend/.env; set +a
(cd backend && dotnet ef database update --project backend.csproj)
ASPNETCORE_ENVIRONMENT=Development \
ASPNETCORE_URLS=http://localhost:5046 \
dotnet run --project backend/backend.csproj --no-launch-profile
```

В другом терминале запустите frontend:

```sh
cd frontend
pnpm install --frozen-lockfile
pnpm dev --host 127.0.0.1
```

Обычно frontend доступен на `http://127.0.0.1:5173`, backend — на `http://localhost:5046`. Vite направляет относительные запросы `/api` на backend. Проверка backend:

```sh
curl --fail http://localhost:5046/health
```

Bootstrap-администратор создаётся только при отсутствии администраторов в базе. Его локальные реквизиты берутся из `backend/.env`; не публикуйте их и не добавляйте файл в Git.

## Демонстрационные данные

Загрузчик использует существующий HTTP API и запускается только явно. Запускайте его на отдельной локальной базе после старта backend; нужны `curl` и `jq`. Пароли не хранятся в репозитории:

```sh
TICKETEER_ADMIN_LOGIN='local-admin' \
TICKETEER_ADMIN_PASSWORD='локальный-пароль-администратора' \
TICKETEER_DEMO_PASSWORD='отдельный-локальный-пароль' \
./scripts/load-demo-data.sh
```

Переменная `TICKETEER_API_URL` необязательна, значение по умолчанию — `http://localhost:5046`. Демонстрационный пароль должен содержать не менее 8 символов и не более 72 байт UTF-8. Скрипт создаёт 2 группы, 3 кассиров (`demo.cashier1`–`demo.cashier3`), 3 темы, 25 явно демонстрационных вопросов, 4 билета и 2 экзамена. Повторный запуск проверяет и переиспользует совпадающие демонстрационные записи, поэтому можно безопасно продолжить частично выполненную загрузку. Несовместимые или неоднозначные совпадения останавливают загрузку без перезаписи данных. После сетевого сбоя запустите скрипт повторно: он сначала перечитает существующие записи и намеренно не повторяет неизвестную POST-операцию в рамках того же запуска.

Остановить процессы можно через `Ctrl+C`, базу — без потери данных:

```sh
docker compose stop db
```

## Проверки

```sh
dotnet build backend/backend.csproj
dotnet build backend/backend.csproj --configuration Release

# Тесты создают отдельные временные базы и удаляют их после каждого сценария.
TICKETEER_TEST_POSTGRES='Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres' \
  dotnet test backend.Tests/backend.Tests.csproj

cd frontend
pnpm format
pnpm type-check
pnpm lint
pnpm build
pnpm exec prettier --check src/
```

Для production нужны HTTPS и reverse proxy: он должен отдавать собранную SPA с history fallback и направлять `/api` в backend. Секреты и строка подключения передаются backend только через окружение.

## Документация

- [Функциональные требования](docs/requirements.md)
- [HTTP API](docs/api.md)
- [Архитектура](docs/architecture.md)
