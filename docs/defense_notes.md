# Шпаргалка к защите курсовой работы

**Тема:** Вариант №2. «Планировщик задач» (C# / WPF / .NET 8)  
**Цель:** аргументированно подтвердить соответствие требованиям на оценку **«Отлично»** (классы, инкапсуляция, наследование/полиморфизм, интерфейсы и события).

---

## 1. Краткая речь на 1.5–2 минуты

> «В рамках курсовой работы по варианту №2 разработано настольное WPF-приложение «Планировщик задач» на языке C# (.NET 8) без сторонних UI-фреймворков.
>
> Архитектура разделена на доменную модель, слой хранения данных, менеджер бизнес-логики и слой представления WPF.
> В основе модели лежит абстрактный класс `TaskBase`, инкапсулирующий состояние задачи и валидацию полей, и два его наследника — `WorkTask` (рабочая задача с названием проекта) и `PersonalTask` (личная задача с категорией). Наследники переопределяют виртуальные и абстрактные члены (`DefaultPriority`, `TaskTypeLabel`, `ExtraInfoLabel`, `GetDeadlineStatus()`, `GetSummary()`), а при сохранении в JSON используется полиморфная сериализация с дискриминатором `"$type"`.
>
> Работа с хранилищем вынесена за интерфейс `ITaskRepository` (реализация `JsonTaskRepository`), что позволяет заменить формат хранения на XML или базу данных без правки интерфейса и логики. Для реактивности интерфейса `TaskBase` реализует `INotifyPropertyChanged`.
>
> Слабая связанность бизнес-логики и WPF-интерфейса обеспечена событийной моделью в `TaskManager`: события `TaskAdded`, `TaskStatusChanged`, `TaskDeleted` и `TasksChanged` с пользовательским классом `TaskChangedEventArgs` одновременно обновляют интерфейс и запускают автосохранение. Корректность ядра подтверждена 6 модульными тестами.»

---

## 2. Ответы на типовые вопросы преподавателя

### Вопрос 1: «Где в проекте инкапсуляция и зачем она нужна?»
- **Где смотреть в коде:** `src/TaskPlannerWpf/Models/TaskBase.cs`.
- **Как устроено:**
  - Поля `_title`, `_description`, `_dueDate`, `_priority`, `_status`, `_completedAt` полностью скрыты (`private`).
  - Свойства `Title`, `Description`, `DueDate` проверяют инварианты в `set` (непустой заголовок до 120 символов, описание до 1000 символов, корректная дата) и выбрасывают `ArgumentException` / `ArgumentOutOfRangeException`.
  - Свойства `Status` и `CompletedAt` имеют `protected set` — из окна WPF нельзя присвоить статус напрямую в обход логики.
  - Изменение статуса возможно только через доменные методы `StartProgress()`, `MarkCompleted()`, `Postpone()`, `ResetToPlanned()`, которые гарантируют согласованность: например, `MarkCompleted()` автоматически выставляет `CompletedAt = DateTime.Now`, а `Postpone()` или `StartProgress()` сбрасывают `CompletedAt = null`.

### Вопрос 2: «Где наследование и полиморфизм? Как это видно в работе?»
- **Где смотреть в коде:**
  - Базовый класс: `src/TaskPlannerWpf/Models/TaskBase.cs`
  - Наследники: `src/TaskPlannerWpf/Models/WorkTask.cs` и `src/TaskPlannerWpf/Models/PersonalTask.cs`
  - Диалог выбора типа: `src/TaskPlannerWpf/Views/AddTaskWindow.xaml.cs` (`ApplyTaskTypeDefaults`)
- **Как устроено:**
  - `WorkTask` добавляет свойство `ProjectName`, а `PersonalTask` — `Category`.
  - Оба класса переопределяют (`override`) `TaskTypeLabel`, `ExtraInfoLabel`, `DefaultPriority` (`High` для рабочих и `Medium` для личных — это сразу видно при переключении радиокнопок в окне `AddTaskWindow`), `GetDeadlineStatus()` (для `WorkTask` строгий контроль SLA: «Просрочено (критично)», «Срочно (≤ 2 дн.)», «В графике»; для `PersonalTask` мягкая оценка: «Срок прошёл», «На сегодня», «Запланировано`) и `GetSummary()`.
  - Список в `MainWindow` и `TaskManager` работают полиморфно с коллекцией `TaskBase`, вызывая виртуальные свойства/методы без `switch` по конкретному типу.
  - На уровне хранения `TaskBase` помечен атрибутами `[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]` и `[JsonDerivedType(...)]`, поэтому при загрузке `tasks.json` объекты восстанавливаются в исходные классы `WorkTask` и `PersonalTask`.

### Вопрос 3: «Зачем здесь интерфейсы и какие именно использованы?»
- **Где смотреть в коде:**
  - `src/TaskPlannerWpf/Interfaces/ITaskRepository.cs`
  - `src/TaskPlannerWpf/Data/JsonTaskRepository.cs`
  - `src/TaskPlannerWpf/Services/TaskManager.cs` (конструктор принимает `ITaskRepository`)
  - `tests/TaskPlannerWpf.Tests/Program.cs` (`FakeTaskRepository : ITaskRepository`)
  - `src/TaskPlannerWpf/Models/TaskBase.cs` (`INotifyPropertyChanged`)
- **Аргументация:**
  1. **`ITaskRepository`** реализует принцип инверсии зависимостей (DIP): `TaskManager` не привязан к `System.Text.Json` или файловой системе. Можно написать `XmlTaskRepository` или `SqliteTaskRepository` и передать в `TaskManager` без изменения ни одной строчки в бизнес-логике и UI. Кроме того, в автотестах подставляется `FakeTaskRepository` в памяти.
  2. **`INotifyPropertyChanged`** — стандартный интерфейс привязки данных в WPF. Когда меняется `Status` или `CompletedAt`, интерфейс автоматически перерисовывает бейджи статуса, оценку срока и карточку задачи.

### Вопрос 4: «Как реализованы события и что они дают архитектуре?»
- **Где смотреть в коде:**
  - `src/TaskPlannerWpf/Events/TaskChangedEventArgs.cs`
  - `src/TaskPlannerWpf/Services/TaskManager.cs` (`TaskAdded`, `TaskStatusChanged`, `TaskDeleted`, `TasksChanged`)
  - `src/TaskPlannerWpf/Views/MainWindow.xaml.cs` (`SubscribeToManagerEvents`)
- **Аргументация:**
  - `TaskManager` ничего не знает о WPF (`MainWindow`, `ListBox`, `TextBlock`), он лишь публикует события с пользовательскими аргументами `TaskChangedEventArgs` (действие, ссылка на задачу, предыдущий и новый статус, время, текстовое сообщение).
  - На события подписаны сразу два независимых потребителя:
    1. Внутренний обработчик автосохранения `OnAutoSaveTasksChanged` в `TaskManager`, сохраняющий данные через `ITaskRepository` при любом изменении, кроме начальной загрузки `Loaded`.
    2. Окно `MainWindow`, которое обновляет отфильтрованный список, счётчики в шапке и выводит журнал последнего действия в нижней строке состояния.

### Вопрос 5: «Как работает сохранение и загрузка при первом запуске?»
- **Где смотреть в коде:** `src/TaskPlannerWpf/Data/JsonTaskRepository.cs`.
- При запуске `MainWindow` вызывает `TaskManager.Load()`, который обращается к `JsonTaskRepository.LoadTasks()`.
- Если файл `Data/tasks.json` отсутствует, метод `CreateDemoTasks()` создаёт 5 демонстрационных задач (рабочие и личные, с разными статусами и приоритетами) и сохраняет их в JSON.
- При последующих запусках `JsonSerializer.Deserialize<List<TaskBase>>` восстанавливает задачи с точными типами (`WorkTask` / `PersonalTask`). Настройки `WriteIndented = true`, `UnsafeRelaxedJsonEscaping` и `JsonStringEnumConverter` делают файл читаемым для человека.

### Вопрос 6: «Почему в коде статус называется `PlannerTaskStatus`, а не `TaskStatus`?»
- В .NET уже существует встроенное перечисление `System.Threading.Tasks.TaskStatus` (в глобально импортируемом пространстве `System.Threading.Tasks`). Отдельное имя `PlannerTaskStatus` исключает неоднозначность и конфликты имён при компиляции.
