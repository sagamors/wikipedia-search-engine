# Wikipedia Search Engine

## Описание проекта

В течение курса вы будете разрабатывать небольшую полнотекстовую поисковую систему по статьям Википедии.

К концу курса система будет состоять из следующих сервисов:

* `crawler` — скачивает страницы Википедии;
* `indexer` — извлекает текст из HTML и индексирует документы;
* `embedding-service` — генерирует embeddings;
* `search-api` — предоставляет REST API для поиска;
* `postgresql` — хранит скачанные страницы;
* `elasticsearch` — хранит поисковый индекс.

# Архитектурные ограничения

В рамках курса используются следующие правила.

## 1. Каждый сервис запускается отдельно

Каждый компонент является отдельным приложением.

Каждый сервис имеет:

* собственный Dockerfile;
* собственный main.go;
* собственную конфигурацию.

---

## 2. PostgreSQL является источником истины

Скачанные страницы должны храниться только в PostgreSQL.

Запрещается:

* хранить HTML в Elasticsearch;
* повторно скачивать страницы из Википедии.

---

## 3. Elasticsearch используется только для поиска

Elasticsearch хранит:

* title;
* body;
* url;
* embedding.

---

## 4. Embeddings генерируются отдельным сервисом

Сервис `indexer` не должен знать:

* как устроена ML модель;
* какая библиотека используется;
* где выполняется inference.

`indexer` получает embedding через gRPC.

# Домашнее задание №2. Web Crawler

## Цель

Реализовать сервис, который умеет обходить Википедию и сохранять страницы в PostgreSQL.

## Что нужно сделать

Необходимо реализовать сервис: crawler

Сервис получает начальный URL: https://en.wikipedia.org/wiki/Elasticsearch

и должен:

1. скачать HTML страницы;
2. извлечь ссылки `/wiki/...`;
3. перейти по найденным ссылкам;
4. сохранить страницу в PostgreSQL;
5. избежать повторного скачивания.

## Что должно получиться после выполнения

После запуска crawler:

* PostgreSQL содержит до 100 страниц;
* каждая страница имеет:
  * url;
  * title;
  * html;
  * status;
  * created_at;
* отсутствуют дубликаты.

## Техническое описание

### Шаг 1

Создать таблицу:

```sql
CREATE TABLE pages (

    id BIGSERIAL PRIMARY KEY,

    url TEXT UNIQUE NOT NULL,

    title TEXT,

    html TEXT NOT NULL,

    status INTEGER,

    created_at TIMESTAMP

);
```

### Шаг 2

Скачать HTML через HTTP GET.

Например:

```text
GET

https://en.wikipedia.org/wiki/Elasticsearch
```

### Шаг 3

Извлечь ссылки:

```text
/wiki/Lucene

/wiki/Search_engine

/wiki/Information_retrieval

/wiki/Apache_Lucene
```

### Шаг 4

Реализовать BFS обход.

Поддержать:

```text
maxDepth = 2

maxPages = 100
```

### Шаг 5

Реализовать защиту от повторного обхода.

## API

```go
type Crawler interface {
    Crawl(seed string) error

}
```

## Критерии приемки

* страницы скачиваются;
* страницы сохраняются в PostgreSQL;
* отсутствуют дубликаты;
* crawler не зацикливается;
* соблюдаются ограничения:
  * maxDepth;
  * maxPages.
  
# Домашнее задание №3. Indexer

## Цель

Научиться извлекать текст из HTML и индексировать документы в Elasticsearch.

## Что нужно сделать

Реализовать сервис: indexer

Сервис должен:

1. читать документы из PostgreSQL;
2. очищать HTML;
3. извлекать title;
4. извлекать body;
5. создавать индекс;
6. индексировать документы в Elasticsearch.

## Что должно получиться после выполнения

После запуска:

* существует индекс: wiki_pages

Каждый документ имеет вид:

```json
{
"id":1,
"url":"https://en.wikipedia.org/wiki/Elasticsearch",
"title": "Elasticsearch",
"body": "Elasticsearch is a search engine ..."
}
```

## Техническое описание

### Шаг 1

Получить страницы из PostgreSQL:

```sql
SELECT *

FROM pages
```

### Шаг 2

Извлечь title.

Например:

```html
<h1 id="firstHeading">

Elasticsearch

</h1>
```

↓

```text
Elasticsearch
```

### Шаг 3

Извлечь body.

Например:

```html
<p>

Elasticsearch is a search engine based on Apache Lucene.

</p>
```

↓

```text
Elasticsearch is a search engine based on Apache Lucene.
```

Необходимо:

* удалить HTML теги;
* удалить script;
* удалить style;
* объединить текст в одну строку.

### Шаг 4

Создать индекс:

```json
PUT wiki_pages

{

"mappings": {

    "properties": {

      "id": {

        "type":"long"

      },

      "url": {

        "type":"keyword"

      },

      "title": {

        "type":"text"

      },

      "body": {

        "type":"text"

      }

    }

}

}
```

### Шаг 5

Выполнить Bulk Indexing.

Например:

```text
POST _bulk
```

Отправить сразу несколько документов.

## API

```go
type Indexer interface {

    Run(ctx context.Context) error

}
```

## Критерии приемки

* индекс создается автоматически;
* документы индексируются через Bulk API;
* title корректно извлекается;
* body корректно очищается;
* url сохраняется в Elasticsearch;
* повторный запуск индексатора не приводит к ошибкам.


# Домашнее задание №4. BM25 Search API

## Цель

Реализовать полнотекстовый поиск по документам, используя встроенный алгоритм ранжирования Elasticsearch — BM25.

После выполнения задания пользователь должен иметь возможность выполнять поисковые запросы и получать наиболее релевантные документы.

## Что нужно сделать

Необходимо реализовать сервис: search-api

Сервис должен предоставлять REST API: GET /search

Query parameters:

```text
q      - поисковый запрос
from   - смещение
size   - количество документов
```

## Что должно получиться после выполнения

Запрос: GET /search?q=distributed systems

должен возвращать:

```json
{
  "hits": [
    {
      "title": "Distributed computing",
      "url": "https://en.wikipedia.org/wiki/Distributed_computing",
      "score": 13.42
    }
  ]
}
```

## Техническое описание

### Шаг 1

Реализовать endpoint: GET /search

### Шаг 2

Выполнить запрос в Elasticsearch.

Использовать: multi_match

Пример:

```json
POST wiki_pages/_search

{
  "query": {
    "multi_match": {
      "query":
      "distributed systems",
      "fields": [
        "title^3",
        "body^1"
      ]
    }
  }
}
```

### Что означает

```text
title^3
```

Поле title в 3 раза важнее.

Например:

Документ:

```text
Title:

Distributed Systems

Body:

Lorem ipsum...
```

должен иметь больший score, чем:

```text
Title:
    Random article
Body:
    distributed systems...
```

### Шаг 3

Поддержать пагинацию.
Использовать:

```json
{
  "from":0,
  "size":10
}
```

## API

Request:

```text
GET /search?q=elasticsearch&from=0&size=10
```

Response:

```json
{
"hits":[
    {
      "title":"Elasticsearch",
      "url":"https://en.wikipedia.org/wiki/Elasticsearch",
      "score":12.3
    }
]
}
```

## Критерии приемки

* поиск работает;
* поиск выполняется одновременно по:
  * title;
  * body;
* title имеет больший вес;
* результаты отсортированы по score;
* поддерживается пагинация.


# Домашнее задание №5. Embedding Service

## Цель

Научиться генерировать embeddings для документов и сохранять их в Elasticsearch.

## Что нужно сделать

Реализовать сервис: embedding-service

Сервис должен предоставлять gRPC API: Embed(text) -> vector

## Что такое embedding

Embedding — это числовое представление текста.

Например:

Текст:

```text
Elasticsearch is a search engine
```
↓
Embedding:

```text
[0.12, -0.43, 0.89, ...]
```

Документы со схожим смыслом должны иметь похожие embeddings.

Например:
```text
How search engines work
Search Engine
Information Retrieval
```

должны находиться рядом в векторном пространстве.

## Что должно получиться после выполнения

Документ в Elasticsearch:

```json
{
"id":1,
"url": "https://en.wikipedia.org/wiki/Elasticsearch",
"title": "Elasticsearch",
"body": "Elasticsearch is a search engine ...",
"embedding":[0.12, -0.45, 0.91, ...]
}
```

## Техническое описание

### Шаг 1

Реализовать gRPC сервис.

```proto
syntax = "proto3";
package embedding;
service EmbeddingService {
  rpc Embed(
      EmbedRequest
  )

  returns (
      EmbedResponse
  );
}
```

Request:

```proto
message EmbedRequest {
    string text = 1;
}
```

Response:

```proto
message EmbedResponse {
    repeated float vector = 1;
}
```

### Шаг 2

Выбрать модель.
Рекомендуется:

```text
all-MiniLM-L6-v2
```

Причины:
* бесплатная;
* небольшая;
* быстро работает;
* размер embedding:

```text
384
```

### Шаг 3

Indexер должен обращаться к embedding-service.

Например:

```text
Indexer
↓
grpc
↓
Embedding Service
↓
[0.12,-0.43,...]
↓
Indexer
↓
Elasticsearch
```

### Шаг 4

Добавить новое поле в mapping.

```json
PUT wiki_pages

{
"mappings": {
    "properties": {
      "embedding": {
        "type":"dense_vector",
        "dims":384,
        "index":true,
        "similarity":"cosine"
      }
    }
}
}
```

## Почему embeddings генерируются отдельно

В рамках курса запрещается использовать встроенную генерацию embeddings в Elasticsearch.

Причины:
1.Не все версии Elasticsearch поддерживают эту возможность.
2.Функциональность зависит от лицензии.
3.В production-системах ML модель часто выносится в отдельный сервис.

## Критерии приемки
* реализован gRPC сервис;
* embeddings имеют размер 384;
* indexer получает embeddings через gRPC;
* embeddings сохраняются в Elasticsearch.

# Домашнее задание №6. Vector Search

## Цель

Реализовать поиск по смыслу с использованием embeddings.

## Что нужно сделать

Добавить новый endpoint:

```text
GET /semantic
```

Query params:

```text
q k
```

## Что должно происходить

Пользователь выполняет запрос:

```text
how search engines work
```

search-api:

1.Получает embedding запроса.

```text
grpc
↓
embedding-service
↓
[0.12,-0.42,...]
```

2.Выполняет kNN поиск в Elasticsearch.

3.Возвращает наиболее похожие документы.

## Что должно получиться

Запрос:

```text
GET /semantic?q=how search engines work
```

должен находить:

```text
Search Engine
Information Retrieval
Lucene
Elasticsearch
```

Даже если в документе нет точного совпадения слов.

## Техническое описание

### Шаг 1

Получить embedding запроса.

Например:

```text
how search engines work
↓
[0.12,-0.45,...]
```

### Шаг 2

Выполнить kNN запрос.

Пример:

```json
POST wiki_pages/_search

{
  "knn": {
    "field": "embedding",
    "query_vector": [0.12, -0.45, ...],
    "k": 10,
    "num_candidates": 100
  }
}
```

### Что означают параметры

```text
field
```

Поле с embeddings.

```text
query_vector
```

Embedding поискового запроса.

```text
k
```

Количество документов в ответе.

```text
num_candidates
```

Количество кандидатов, которые Elasticsearch рассматривает перед ранжированием.

Чем больше:
* тем выше качество;
* тем медленнее поиск.

### Шаг 3

Преобразовать ответ Elasticsearch.

Вернуть:

```json
{
"hits":[
    {
      "title":"Search Engine",
      "url":"https://en.wikipedia.org/wiki/Search_engine",
      "score":0.93
    }
]
}
```

## API

Request:

```text
GET /semantic?q=how search engines work&k=10
```

Response:

```json
{
"hits":[
    {
      "title":"Search Engine",
      "url": "https://en.wikipedia.org/wiki/Search_engine",
      "score":0.93
    }
]
}
```

## Критерии приемки
* search-api получает embedding через gRPC;
* выполняется kNN поиск;
* поиск находит документы по смыслу;
* документы возвращаются по убыванию score.