# Cinema-test

Учебный проект «Кинотеатр»: серверная часть на ASP.NET Core Web API + desktop-клиент на Windows Forms.

Репозиторий: https://github.com/alexgogogo24/Cinema-test

---

## 🧩 Состав решения

| Проект | Назначение |
|---|---|
| `Cinema.Api` | REST API (ASP.NET Core, `net8.0`), Swagger, Dapper, MS SQL Server |
| `Cinema.Shared` | Общие модели и DTO для API и клиента |
| `Cinema` | WinForms-клиент (`net8.0-windows`) |

---

## 🛠 Технологии

- **ASP.NET Core Web API** — REST-эндпоинты, Swagger/OpenAPI
- **Dapper** — доступ к данным через явные SQL-запросы
- **MS SQL Server** — база данных `cinema_bd`
- **BCrypt.Net-Next** — хеширование паролей
- **ClosedXML** — импорт данных из Excel
- **Windows Forms** — десктопный интерфейс для клиентов и сотрудников
- **Swagger UI** — ручная проверка и документация API

---

## 📋 Требования

- .NET SDK 8.0 или новее (проект собирался на .NET SDK 10.0.401)
- MS SQL Server (LocalDB или полноценный экземпляр)
- Windows для запуска WinForms-клиента

---

## 🚀 Запуск сервера (API)

1. Убедитесь, что в `appsettings.json` указана корректная строка подключения:

```json
{
  "ConnectionStrings": {
    "CinemaDb": "Server=ВАШ_СЕРВЕР;Database=cinema_bd;Integrated Security=True;TrustServerCertificate=True;"
  }
}
```

2. Восстановите зависимости и запустите проект `Cinema.Api`:

```bash
dotnet restore
dotnet run --project Cinema.Api
```

Сервер поднимается на `http://192.168.0.16:5000`.  
Swagger доступен по адресу: `http://localhost:5000/swagger`.

При старте выполняется:
- инициализация и наполнение БД (`DbInitializer.EnsureSeededAsync`);
- импорт Excel-файлов (`FullDatabaseImporter.ImportAllAsync`);
- запись лога запросов в `api.log` (рядом с исполняемым файлом API).

---

## ⚙️ Конфигурация и импорт

Импорт выполняется из четырёх Excel-файлов, лежащих в `Cinema.Api`:

- `Cinema_Users_import.xlsx`
- `Cinema_Movies_Sessions_import.xlsx`
- `Cinema_Tickets_import.xlsx`
- `Cinema_Reviews_import.xlsx`

Импорт срабатывает при запуске сервера. Если база уже создана и заполнена, повторный импорт может не выполняться или выполняться по логике импортёра — проверяйте консольный вывод при старте.

---

## 🔐 Авторизация и роли

- `POST /api/auth/login` — вход, возвращает данные пользователя.
- Пароли хранятся в виде BCrypt-хешей.
- Роли:
  - **администратор** — управление фильмами, залами, сеансами, сотрудниками, справочниками, пользователями;
  - **сотрудник / кассир** — работа с заказами, билетами, сеансами в рамках своей роли;
  - **клиент** — каталог, покупка билетов, личный кабинет, отзывы.

Точные ограничения по ролям определяются контроллерами и клиентской логикой.

---

## 🌐 Основные эндпоинты

### Auth
- `POST /api/auth/login` — вход.

### Movies
- `GET /api/movies/catalog` — каталог фильмов.
- `GET /api/movies/films?search=` — список фильмов для редактирования.
- `GET /api/movies/{id}` — детали фильма.
- `GET /api/movies/for-selection` — фильмы для выбора.
- `GET /api/movies/edit/{id}` — данные для редактирования.
- `PUT /api/movies/edit` — сохранение изменений.
- `DELETE /api/movies/{id}` — удаление фильма.

### Sessions
- `GET /api/sessions/by-movie/{movieId}` — сеансы по фильму (для покупки).
- `GET /api/sessions/{sessionId}/occupied-seats` — занятые места.
- `GET /api/sessions/by-id/{id}` — сеанс по ID.
- `POST /api/sessions` — создание сеанса (с проверкой дублей).
- `PUT /api/sessions/{id}` — обновление сеанса.
- `DELETE /api/sessions/{id}` — удаление сеанса с каскадным удалением билетов и заказов.
- `GET /api/sessions/manage/by-movie/{movieId}` — сеансы для администрирования.

### Tickets
- `GET /api/tickets?search=` — список билетов.
- `GET /api/tickets/by-user/{userId}` — билеты пользователя.
- `POST /api/tickets` — добавление билета.
- `PUT /api/tickets/{id}` — обновление билета.
- `DELETE /api/tickets/{id}` — удаление билета.

### Halls
- `GET /api/halls` — список залов.
- `GET /api/halls/types` — типы залов.
- `POST /api/halls` — добавление зала.
- `PUT /api/halls/{id}` — обновление зала.
- `DELETE /api/halls/{id}` — удаление зала.

Также в API присутствуют контроллеры `Dictionaries`, `Employees`, `Orders`, `Reviews`, `Users` — их маршруты и назначение можно посмотреть в Swagger.

---

## 🖥 Клиентское приложение (WinForms)

Клиент `Cinema` содержит формы для:

- входа и регистрации (`LoginForm`, `RegisterForm`);
- каталога и деталей фильма (`CatalogForm`, `MovieDetailsForm`);
- покупки билета (`BuyTicketForm`, `PaymentWaitingForm`);
- личного кабинета и «Моих билетов» (`UserForm`, `UserTicketsForm`);
- отзывов (`ReviewsForm`);
- администрирования: фильмы, залы, сеансы, билеты, сотрудники (`AdminMenuForm`, `FilmsEditForm`, `HallsEditForm`, `SessionsManageForm`, `TicketsEditForm`, `EmployeesStatusForm`).

Запуск:

```bash
dotnet run --project Cinema
```

Клиент обращается к API по адресу, настроенному в `ApiClient.cs` (по умолчанию — локальный сервер на порту 5000). При необходимости измените базовый URL перед запуском.

---

## 🧪 Тестирование

Автоматизированные unit-тесты в репозитории отсутствуют. Проверка выполнялась вручную через Swagger UI и WinForms-клиент. Подробный тест-план и результаты — в отдельном отчёте.

---

## 📌 Примечания

- Проект учебный; часть функций может быть реализована не полностью или требовать доработки.
- Для корректной работы импорта Excel файлы должны находиться в папке `Cinema.Api` и иметь указанные имена.
- При смене экземпляра SQL Server обновите строку подключения в `appsettings.json`.
