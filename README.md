# Планировщик задач (WPF / C# / .NET 8)

Курсовая работа по программированию — **Вариант №2. «Планировщик задач»**.  
Настольное приложение на чистом **WPF** (`.NET 8`, без сторонних UI-фреймворков) с применением объектно-ориентированного программирования, интерфейсов и событийной модели.

---

## Реализованный функционал

- **Список задач и сортировка:** отображение задач с переключением сортировки по сроку выполнения (сначала ближайшие / сначала поздние) и по приоритету (сначала высокий / сначала низкий).
- **Фильтрация по статусу (`ComboBox`):** «Все», «Запланировано», «В процессе», «Выполнено», «Отложено».
- **Добавление задачи:** модальное диалоговое окно (`AddTaskWindow`) с выбором типа задачи (`WorkTask` или `PersonalTask`), вводом заголовка, описания, срока выполнения (`DatePicker`), приоритета и специфичного поля (проект или категория), а также валидацией.
- **Управление статусами:** перевод выбранной задачи в статус «В процессе», «Выполнено» или «Отложено» с мгновенным обновлением списка, счётчиков и даты завершения.
- **Удаление задачи:** удаление выбранной задачи с диалогом подтверждения.
- **Сохранение и загрузка (JSON):** автоматическое сохранение изменений в `Data/tasks.json` с поддержкой полиморфной сериализации и автоматической загрузкой 5 демонстрационных задач при первом запуске.
- **Просмотр JSON:** встроенное окно `JsonPreviewWindow` для инспекции сохранённого файла `tasks.json`.

---

## Архитектура и принципы ООП

| Принцип / инструмент | Реализация в проекте | Назначение и аргументация |
|---|---|---|
| **Классы и инкапсуляция** | `Models/TaskBase.cs` | Валидация `Title`, `Description`, `DueDate` в сеттерах; свойства `Status` и `CompletedAt` закрыты (`protected set`) и изменяются только доменными методами `StartProgress()`, `MarkCompleted()`, `Postpone()`, `ResetToPlanned()`. |
| **Наследование и полиморфизм** | `WorkTask : TaskBase`, `PersonalTask : TaskBase` | Наследники добавляют собственные поля (`ProjectName` и `Category`) и переопределяют `TaskTypeLabel`, `ExtraInfoLabel`, `DefaultPriority`, `GetDeadlineStatus()`, `GetSummary()`. В JSON используется полиморфный дискриминатор `"$type"` (`"work"` / `"personal"`). |
| **Интерфейсы** | `ITaskRepository`, `INotifyPropertyChanged` | `ITaskRepository` изолирует логику `TaskManager` от способа хранения данных (JSON легко заменить на XML или SQLite без переписывания UI). `INotifyPropertyChanged` в `TaskBase` обеспечивает мгновенный отклик привязок WPF. |
| **События** | `TaskManager` (`TaskAdded`, `TaskStatusChanged`, `TaskDeleted`, `TasksChanged`) + `TaskChangedEventArgs` | Слабая связанность бизнес-логики и UI: интерфейс обновляет список, счётчики и строку статуса по событиям, а автосохранение подписано на `TasksChanged`. |

---

## Структура проекта

```text
TaskPlannerWpf/
├── TaskPlannerWpf.sln
├── .gitignore
├── README.md
├── src/
│   └── TaskPlannerWpf/
│       ├── Models/
│       │   ├── PlannerTaskStatus.cs
│       │   ├── TaskPriority.cs
│       │   ├── TaskBase.cs
│       │   ├── WorkTask.cs
│       │   └── PersonalTask.cs
│       ├── Interfaces/
│       │   └── ITaskRepository.cs
│       ├── Data/
│       │   └── JsonTaskRepository.cs
│       ├── Events/
│       │   └── TaskChangedEventArgs.cs
│       ├── Services/
│       │   └── TaskManager.cs
│       ├── Converters/
│       │   └── TaskDisplayConverters.cs
│       └── Views/
│           ├── MainWindow.xaml / .cs
│           ├── AddTaskWindow.xaml / .cs
│           └── JsonPreviewWindow.xaml / .cs
├── tests/
│   └── TaskPlannerWpf.Tests/          # Модульные тесты ядра (6 сценариев)
├── tools/
│   ├── ScreenshotRunner/              # Генератор проверочных скриншотов WPF
│   └── ReportGenerator/               # Генератор отчёта .docx по ГОСТу (OpenXML)
└── docs/
    ├── worklog.md                     # Конспект этапов разработки
    ├── defense_notes.md               # Шпаргалка для защиты курсовой
    ├── screenshots/                   # Скриншоты работы приложения
    └── Курсовая_отчет.docx            # Итоговый отчёт
```

---

## Сборка, запуск и тестирование

Требуется установленный **.NET 8 SDK** (или новее с пакетом `net8.0-windows`).

```powershell
# Сборка всего решения
dotnet build TaskPlannerWpf.sln

# Запуск WPF-приложения
dotnet run --project src/TaskPlannerWpf/TaskPlannerWpf.csproj

# Запуск модульных тестов ядра
dotnet run --project tests/TaskPlannerWpf.Tests/TaskPlannerWpf.Tests.csproj
```

---

## Скриншоты работы приложения

1. Стартовое окно с загруженными демо-задачами: [`01_main_window.png`](docs/screenshots/01_main_window.png)
2. Диалоговое окно создания задачи: [`02_add_task_dialog.png`](docs/screenshots/02_add_task_dialog.png)
3. Фильтрация по статусу и сортировка по приоритету: [`03_filter_and_sort.png`](docs/screenshots/03_filter_and_sort.png)
4. Изменение статусов и обновление строки событий: [`04_status_changed.png`](docs/screenshots/04_status_changed.png)
5. Удаление задачи, перезагрузка и полиморфный JSON: [`05_delete_and_json.png`](docs/screenshots/05_delete_and_json.png)
