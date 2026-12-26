# AGENTS.md — правила работы агента в репозитории

Обязательны при любом изменении кода. Каждое правило **проверяемо**: после работы оно либо выполнено, либо нарушено — без субъективных оценок («красиво», «достаточно»).

## 1. Границы слоёв (Clean Architecture)

```
Domain ← Application ← Infrastructure ← Api
```

| Правило | Как проверить |
|---------|----------------|
| Domain не зависит от Application, Infrastructure, Api | В Domain `*.csproj` нет ProjectReference на другие слои; в Domain-файлах нет `using` на namespace других слоёв |
| Application не зависит от Infrastructure или Api | В Application `*.csproj` нет ProjectReference на Infrastructure/Api; нет `using Microsoft.EntityFrameworkCore` |
| Api/Infrastructure могут зависеть от Application и Domain | ProjectReference только «вниз» по стрелке архитектуры |
| Контроллер не использует репозиторий напрямую | В `Controllers/*.cs` в конструкторе нет `I*Repository` — только use-case / service интерфейсы |
| Бизнес-инварианты живут в Domain | Смена статуса, soft delete, валидация дат/сумм — методы сущности; Application только оркестрирует |

## 2. Размещение артефактов

| Артефакт | Каталог (относительно `src/`) | Как проверить |
|----------|-------------------------------|----------------|
| Сущность | `{Solution}.Domain/Entities/` | Файл есть; класс без EF-атрибутов и без зависимостей от внешних слоёв |
| Value Object | `{Solution}.Domain/ValueObjects/` | Файл есть |
| Domain-исключение | `{Solution}.Domain/Exceptions/` | Наследует базовое Domain-исключение проекта (если оно есть) |
| Интерфейс репозитория | `{Solution}.Application/Abstractions/Repositories/` | Только интерфейс; сигнатуры без `DbContext`/`DbSet` |
| Интерфейс use-case | `{Solution}.Application/Abstractions/UseCases/` | Методы возвращают DTO, примитивы или `Task` |
| DTO | `{Solution}.Application/DTOs/` | Предпочтительно `sealed record`; входные DTO с валидацией |
| Сервис Application | `{Solution}.Application/Services/` | Класс реализует соответствующий `I*Service` |
| EF Configuration | `{Solution}.Infrastructure/.../Configurations/` | `IEntityTypeConfiguration<T>` |
| Репозиторий | `{Solution}.Infrastructure/.../Repositories/` | Реализует `I*Repository` |
| Контроллер | `{Solution}.Api/Controllers/` | `[ApiController]`, явный route prefix |

Имена файлов совпадают с именами типов (`CarFeature.cs` → `class CarFeature`).

## 3. Soft delete (когда фича требует «удалить, но оставить в БД»)

| Правило | Как проверить |
|---------|----------------|
| На сущности есть `IsDeleted` (bool) и `DeletedAt` (DateTime?) | Свойства с `private set` (или аналог инкапсуляции) |
| Есть `SoftDelete()` — выставляет флаги, не удаляет объект | Метод существует; не вызывает инфраструктурное Remove |
| Есть `Restore()` — снимает флаги | Метод существует |
| Повторный `SoftDelete` / `Restore` в неверном состоянии бросает | Тест или код: `InvalidOperationException` (или Domain-исключение) |
| EF: глобальный query filter исключает удалённые | В Configuration: `HasQueryFilter(e => !e.IsDeleted)` (или эквивалент) |
| Чтение для restore обходит filter | В репозитории есть метод с `IgnoreQueryFilters()` (или явный флаг includeDeleted) |
| HTTP DELETE для такой сущности — soft, не hard | В цепочке delete нет `DbSet.Remove` / `Remove(entity)` |
| Есть endpoint восстановления | Существует action restore (например `POST .../{id}/restore`) |

## 4. API-контракт

| Правило | Как проверить |
|---------|----------------|
| У action есть `[ProducesResponseType]` для успеха и основных ошибок | Атрибуты на методе (200/201/204 и 400/404/409 по сценарию) |
| Мутации защищены ролями, если так требует домен | `[Authorize(Roles = "...")]` на action или контроллере |
| Публичный read-only помечен явно | `[AllowAnonymous]` только там, где это требование |
| Тело запроса — DTO с валидацией | `[FromBody] *Dto` + DataAnnotations / FluentValidation |
| Отсутствие сущности → 404 | Сервис: `null` или `KeyNotFoundException` → контроллер `NotFound()` |

## 5. Регистрация DI

| Правило | Как проверить |
|---------|----------------|
| Репозиторий зарегистрирован в Infrastructure DI | Есть `AddScoped<I*Repository, *Repository>()` (или lifetime, принятый в проекте) |
| Use-case сервис зарегистрирован в Api (или Application) DI | Есть `AddScoped<I*Service, *Service>()` |
| Новый aggregate/entity: `DbSet<T>` + ApplyConfiguration | В DbContext есть `DbSet<T>` и вызов configuration в `OnModelCreating` |

## 6. Тесты

| Правило | Как проверить |
|---------|----------------|
| Новое поведение Domain покрыто unit-тестом | Файл в `tests/**/Domain/` (или принятом каталоге unit-тестов) |
| Soft delete в тесте проверяет флаги | Assert на `IsDeleted` / `DeletedAt`, а не «строки нет в БД» |
| Новый публичный endpoint — тест сервиса или integration | Файл в `tests/` связан с сервисом или контроллером |

## 7. Запрещено

| Запрет | Как проверить |
|--------|----------------|
| Секреты и connection string в исходниках (кроме appsettings / user-secrets) | Поиск hardcoded password/secret вне конфигурационных файлов |
| Sync-over-async: `.Result`, `.Wait()` | Поиск этих вызовов в Application/Infrastructure/Api |
| SQL через конкатенацию пользовательского ввода | `ExecuteSqlRaw($"...{input}")` — запрещено |
| Бизнес-логика в контроллере | Контроллер только вызывает сервис и мапит HTTP-коды |

## 8. Порядок работы при новой фиче

1. Domain (сущность / методы / инварианты).
2. EF Configuration + DbSet + (если soft delete) query filter.
3. Интерфейс репозитория → реализация.
4. DTO + интерфейс use-case → сервис.
5. Контроллер + регистрация DI.
6. Unit-тесты Domain; при возможности — сервис / integration.
7. Пройти таблицы выше: каждое «Как проверить» должно давать «да».
