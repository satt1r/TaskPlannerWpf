# Планировщик задач (WPF / C# / .NET 8)

Курсовая работа по программированию — **Вариант №2. «Планировщик задач»**.  
Настольное приложение на **WPF** (`.NET 8`, без сторонних NuGet-пакетов).

---

## Реализованный функционал

- **Список задач и сортировка:** отображение задач с переключением сортировки по дате (ближайшие / поздние) и по приоритету (важные / низкие).
- **Фильтрация по статусу (`ComboBox`):** «Все», «Запланировано», «В процессе», «Выполнено», «Отложено».
- **Добавление задачи:** модальное диалоговое окно (`AddTaskWindow`) с выбором типа задачи (`WorkTask` или `PersonalTask`), вводом заголовка, описания, срока выполнения (`DatePicker`), приоритета и поля «Проект» / «Категория» с валидацией.
- **Управление статусами:** перевод выбранной задачи в статус «В процессе», «Выполнено» или «Отложено» с мгновенным обновлением списка и сводки.
- **Удаление задачи:** удаление выбранной задачи с диалогом подтверждения.
- **Сохранение и загрузка (JSON):** автоматическое сохранение изменений в `Data/tasks.json` с поддержкой полиморфной сериализации и созданием 5 демонстрационных задач при первом запуске.

---

## Архитектура и принципы ООП

| Принцип / инструмент | Реализация в проекте | Назначение и аргументация |
|---|---|---|
| **Классы и инкапсуляция** | `TaskBase.cs` | Валидация `Title`, `Description`, `DueDate` в сеттерах; свойства `Status` и `CompletedAt` имеют `protected set` и изменяются только доменными методами `StartProgress()`, `MarkCompleted()`, `Postpone()`, `ResetToPlanned()`. |
| **Наследование и полиморфизм** | `WorkTask : TaskBase`, `PersonalTask : TaskBase` | Наследники добавляют поля `ProjectName` / `Category` и переопределяют `TaskTypeLabel`, `ExtraInfoLabel`, `DefaultPriority`, `GetDeadlineStatus()`, `GetSummary()`. В JSON используется дискриминатор `"$type"` (`"work"` / `"personal"`). |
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
