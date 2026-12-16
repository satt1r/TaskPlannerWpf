# Планировщик задач (WPF / C# / .NET 8)

Курсовая работа по программированию — **Вариант №2. «Планировщик задач»**.  
Настольное приложение на **WPF** (`.NET 8`, без сторонних NuGet-пакетов).

---

Интерфейс следует [второй странице макета Figma](https://www.figma.com/design/ccGSZOOYdpHufDCQkOPIJr/Untitled?node-id=21-104). В приложении используются встроенные значки и шрифт Inter.

## Реализованный функционал

- **Список задач и сортировка:** отображение задач с переключением сортировки по дате (ближайшие / поздние) и по приоритету (важные / низкие).
- **Поиск и разделы.** Поиск по заголовку, описанию, проекту или категории работает вместе с фильтрами по типу и статусу.
- **Фильтрация по статусу** через боковую панель и `ComboBox` — «Все», «Запланировано», «В процессе», «Выполнено», «Отложено».
- **Добавление и редактирование задачи.** Модальное окно (`AddTaskWindow`) с выбором типа задачи (`WorkTask` или `PersonalTask`), вводом заголовка, описания, срока выполнения (`DatePicker`), приоритета и поля «Проект» / «Категория» с валидацией.
- **Управление статусами:** перевод выбранной задачи в статус «В процессе», «Выполнено» или «Отложено» с мгновенным обновлением списка и сводки.
- **Удаление задачи:** удаление выбранной задачи с диалогом подтверждения.
- **Сохранение и загрузка (JSON):** автоматическое сохранение изменений в `Data/tasks.json` с поддержкой полиморфной сериализации. При первом запуске создаётся пустой список `[]`. Уже существующий файл загружается без изменений.

Если в старой установке остались примеры, закройте приложение и переименуйте `Data/tasks.json` рядом с исполняемым файлом в `tasks.backup.json`. При следующем запуске список будет пуст, а прежние записи останутся в резервной копии.

---

## Архитектура и принципы ООП

| Принцип / инструмент | Реализация в проекте | Назначение и аргументация |
|---|---|---|
| **Классы и инкапсуляция** | `TaskBase.cs` | Валидация `Title`, `Description`, `DueDate` в сеттерах; свойства `Status` и `CompletedAt` имеют `protected set` и изменяются только доменными методами `StartProgress()`, `MarkCompleted()`, `Postpone()`, `ResetToPlanned()`. |
| **Наследование и полиморфизм** | `WorkTask : TaskBase`, `PersonalTask : TaskBase` | Наследники добавляют поля `ProjectName` / `Category` и переопределяют `TaskTypeLabel`, `ExtraName`, `ExtraValue`, `DefaultPriority`, `GetDeadlineStatus()`, `GetSummary()`. В JSON используется дискриминатор `"$type"` (`"work"` / `"personal"`). |
| **Интерфейсы** | `ITaskRepository` (`JsonTaskRepository`) | Изолирует `TaskManager` от формата хранения (JSON легко заменить на XML или БД без правки интерфейса и бизнес-логики). |
| **События** | `TaskManager` (`TaskAdded`, `TaskStatusChanged`, `TaskDeleted`, `TasksChanged`) + `TaskChangedEventArgs` | Слабая связанность логики и UI: окно обновляет список и строку статуса по событиям, а автосохранение подписано на `TasksChanged`. |

---

## Структура проекта

```text
курсовая/
├── TaskPlannerWpf.sln
├── .gitignore
├── README.md
├── TaskPlannerWpf/
│   ├── TaskPlannerWpf.csproj
│   ├── App.xaml / App.xaml.cs
│   ├── Assets/
│   ├── PlannerStyles.xaml
│   ├── MainWindow.xaml / MainWindow.xaml.cs
│   ├── AddTaskWindow.xaml / AddTaskWindow.xaml.cs
│   ├── DeleteTaskWindow.xaml / DeleteTaskWindow.xaml.cs
│   ├── TaskBase.cs
│   ├── WorkTask.cs
│   ├── PersonalTask.cs
│   ├── ITaskRepository.cs
│   ├── JsonTaskRepository.cs
│   └── TaskManager.cs
└── docs/
    ├── worklog.md
    ├── defense_notes.md
    ├── report_config.json
    ├── screenshots/
    └── Курсовая_отчет.docx
```

---

## Сборка и запуск

```powershell
dotnet build TaskPlannerWpf.sln
dotnet run --project TaskPlannerWpf\TaskPlannerWpf.csproj
```
