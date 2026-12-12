# crawler

ДЗ 1. Краулер википедии на C# (.NET 10).

Начинает со страницы https://en.wikipedia.org/wiki/Elasticsearch, обходит ссылки в ширину и сохраняет страницы в Postgres в таблицу `pages`. Глубина 2, не больше 100 страниц. Если страница уже есть в базе, второй раз её не качает.

## Запуск

```
docker compose up --build crawler
```

Посмотреть, что сохранилось:

```
docker compose exec postgres psql -U wiki -d wiki -c "select id, url, title, status from pages"
```

Очистить базу: `docker compose down -v`.

Параметры можно поменять через переменные окружения: `CRAWLER_SEED_URL`, `CRAWLER_MAX_DEPTH`, `CRAWLER_MAX_PAGES`, `CRAWLER_DELAY_MS` (пауза между запросами), `POSTGRES_CONNECTION`.

## Без докера

Postgres всё равно нужен:

```
docker compose up -d postgres
dotnet run --project src/Crawler
```

Тесты: `dotnet test`.

## Код

- `Crawler.cs` — сам обход (BFS)
- `WikiParser.cs` — достаёт ссылки и заголовок из html
- `HttpFetcher.cs` — скачивает страницу
- `PostgresPageStore.cs` — работа с базой
- `Program.cs` — настройки и запуск
