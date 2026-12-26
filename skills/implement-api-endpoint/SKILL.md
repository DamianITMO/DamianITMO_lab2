---
name: implement-api-endpoint
description: Implement a new HTTP API endpoint end-to-end in a Clean Architecture .NET backend — Domain entity or behavior, Application use-case, Infrastructure persistence, Api controller, DI registration, and tests. Use when adding or changing REST endpoints, CRUD actions, soft-delete restore, or any new API surface.
---

# Implement API Endpoint

Пошаговый workflow для нового или изменённого HTTP endpoint в Clean Architecture (Domain → Application → Infrastructure → Api).

Все пункты — **проверяемые критерии приёмки**. После работы пункт либо выполнен, либо нет.

Соблюдай `AGENTS.md` репозитория. Этот skill детализирует порядок и Definition of Done для endpoint-фичи.

## Когда применять

- Новый REST endpoint (GET / POST / PUT / PATCH / DELETE)
- Soft delete и restore
- Новая action в существующем контроллере
- Связка сущность → репозиторий → сервис → контроллер

## Входные данные (собрать до кода)

1. HTTP-метод, route, роли доступа.
2. Request/response shape (DTO).
3. Новая Domain-сущность или изменение существующей.
4. Soft delete нужен, если «удаление» не должно стирать строку из БД.

Если чего-то нет — остановись и уточни, не угадывай контракт API.

## Чеклист (строго по порядку)

### 1. Domain

- [ ] Новая сущность (если нужна) в `Domain/Entities/`. Без ссылок на EF, Application, Api.
- [ ] Инварианты в конструкторе и методах (`ArgumentException` / `InvalidOperationException` / DomainException).
- [ ] Состояние меняется методами сущности, не публичными setter'ами.
- [ ] Soft delete (если нужен):
  - [ ] `IsDeleted` (bool) и `DeletedAt` (DateTime?)
  - [ ] `SoftDelete()` — выставляет флаги; повторный вызов бросает
  - [ ] `Restore()` — снимает флаги; вызов на неудалённой бросает
  - [ ] Мутации (`Update` и т.п.) на удалённой сущности бросают

**Проверка:** в файле сущности нет `using Microsoft.EntityFrameworkCore`; Domain `*.csproj` не ссылается на Infrastructure/Api.

### 2. Application — контракты

- [ ] DTO в `Application/DTOs/` (предпочтительно `sealed record`).
- [ ] Входные DTO с DataAnnotations (или принятой в проекте валидацией).
- [ ] `I*Repository` в `Application/Abstractions/Repositories/` — без типов EF.
- [ ] Soft delete: отдельный метод чтения с удалёнными (`GetByIdIncludingDeletedAsync` или флаг) vs обычный `GetByIdAsync`.
- [ ] `I*Service` в `Application/Abstractions/UseCases/` — методы возвращают DTO / `Task`.

**Проверка:** Application не ссылается на Infrastructure; в интерфейсах репозитория нет `DbContext` / `DbSet`.

### 3. Application — сервис

- [ ] Реализация `I*Service` в `Application/Services/`.
- [ ] Оркестрация: репозиторий + unit of work; без SQL и EF API.
- [ ] Отсутствие сущности → `KeyNotFoundException` или `null` (как принято в проекте).
- [ ] Soft delete вызывает доменный `SoftDelete()`, не инфраструктурный Remove.
- [ ] Restore загружает сущность **включая** удалённые, затем `Restore()`.

**Проверка:** в сервисе нет `DbContext`, нет `Remove(entity)` для soft-delete сценария.

### 4. Infrastructure

- [ ] `IEntityTypeConfiguration<T>`: таблица, ключ, длины/precision, индексы.
- [ ] Soft delete: `HasQueryFilter(e => !e.IsDeleted)` (или эквивалент).
- [ ] `DbSet<T>` в DbContext + `ApplyConfiguration` в `OnModelCreating`.
- [ ] Репозиторий реализует интерфейс; обычные запросы полагаются на filter; restore — `IgnoreQueryFilters()` (или явный includeDeleted).
- [ ] DI: `AddScoped<I*Repository, *Repository>()` в Infrastructure composition root.

**Проверка:** grep репозитория/сервиса — в delete-сценарии soft-delete сущности нет `Remove`.

### 5. Api

- [ ] Action в контроллере; в конструкторе только use-case интерфейс, не репозиторий.
- [ ] Route согласован с существующими (`api/...`).
- [ ] `[ProducesResponseType]` для успеха и ожидаемых ошибок.
- [ ] Мутации: `[Authorize(Roles = "...")]` по требованиям; публичный read — явный `[AllowAnonymous]`.
- [ ] Soft DELETE → 204 (или принятый контракт); restore → 200 + DTO.
- [ ] DI: `AddScoped<I*Service, *Service>()` в Api (или Application) composition root.

**Проверка:** в контроллере нет `I*Repository`; нет расчётов цен/статусов — только вызов сервиса и HTTP-ответ.

### 6. Тесты

- [ ] Domain unit-тесты: инварианты; soft delete/restore (флаги; повторный вызов → exception).
- [ ] При наличии инфраструктуры — unit-тест сервиса (Moq) или integration-тест endpoint.

**Проверка:** тест soft delete assert'ит `IsDeleted == true` и `DeletedAt != null`, а не отсутствие строки в БД.

### 7. Миграции (если схема изменилась)

- [ ] Добавлена EF-миграция после Configuration / DbSet.
- [ ] Сгенерированный `Up`/`Down` не правился без необходимости.

**Проверка:** в Infrastructure есть миграция с именем, отражающим изменение.

## Антипаттерны (отклонять)

| Антипаттерн | Почему |
|-------------|--------|
| `DbContext` в контроллере или Application-сервисе | Ломает границы слоёв |
| Hard delete при требовании soft delete | Данные исчезают; restore невозможен |
| Один `GetById`, то с filter, то без | Неявное поведение; restore ломается |
| Публичные setter'ы вместо методов сущности | Инварианты обходятся снаружи |
| Мутация без `[Authorize]` при требовании ролей | Дыра в доступе |
| Тест без реальной проверки (assert константы) | Всегда зелёный, не ловит регрессии |

## Definition of Done

Endpoint готов только если:

1. Цепочка Controller → Service → Repository → DbContext замкнута.
2. Пункты чеклиста 1–5 выполнены и проверяемы по файлам (`AGENTS.md` §1–5).
3. При soft delete нет физического удаления и есть restore.
4. DI зарегистрирован (Infrastructure + Api/Application).
5. Есть Domain unit-тест на новое поведение сущности.
