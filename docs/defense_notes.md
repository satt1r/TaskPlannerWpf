# Шпаргалка к защите курсовой работы

**Тема:** Вариант №2. «Планировщик задач» (C# / WPF / .NET 8)  
**Цель:** подтвердить соответствие требованиям на оценку **«Отлично»** (классы, инкапсуляция, наследование/полиморфизм, интерфейсы и события).

---

## 1. Краткая речь на 1.5–2 минуты

> «В рамках курсовой работы по варианту №2 разработано настольное WPF-приложение «Планировщик задач» на языке C# (.NET 8) без сторонних библиотек.
>
> В основе доменной модели лежит абстрактный класс `TaskBase`, инкапсулирующий состояние задачи и валидацию полей, и два его наследника — `WorkTask` (рабочая задача с названием проекта) и `PersonalTask` (личная задача с категорией). Наследники переопределяют виртуальные и абстрактные члены (`DefaultPriority`, `TaskTypeLabel`, `ExtraInfoLabel`, `GetDeadlineStatus()`, `GetSummary()`), а при сохранении в JSON используется полиморфная сериализация с дискриминатором `"$type"`.
>
> Работа с хранилищем вынесена за интерфейс `ITaskRepository` (реализация `JsonTaskRepository`), что позволяет заменить формат хранения на XML или базу данных без правки интерфейса и логики.
>
> Слабая связанность бизнес-логики и WPF-интерфейса обеспечена событийной моделью в `TaskManager`: события `TaskAdded`, `TaskStatusChanged`, `TaskDeleted` и `TasksChanged` с классом `TaskChangedEventArgs` одновременно обновляют интерфейс и запускают автосохранение.»

---

## 2. Ответы на типовые вопросы преподавателя

### Вопрос 1: «Где в проекте инкапсуляция и зачем она нужна?»
- **Где смотреть:** `TaskPlannerWpf/TaskBase.cs`.
- **Как устроено:**
  - Поля `_title`, `_description`, `_dueDate` скрыты (`private`).
  - Сеттеры `Title`, `Description`, `DueDate` проверяют ограничения (непустой заголовок до 120 символов, описание до 1000 символов, корректная дата) и выбрасывают `ArgumentException` / `ArgumentOutOfRangeException`.
  - Свойства `Status` и `CompletedAt` имеют `protected set` — из окна WPF нельзя перезаписать статус напрямую.
  - Изменение статуса возможно только через методы `StartProgress()`, `MarkCompleted()`, `Postpone()`, `ResetToPlanned()`, которые автоматически обновляют `CompletedAt`.

### Вопрос 2: «Где наследование и полиморфизм?»
- **Где смотреть:** `TaskBase.cs`, `WorkTask.cs`, `PersonalTask.cs`, `AddTaskWindow.xaml.cs`.
- **Как устроено:**
  - `WorkTask` добавляет `ProjectName`, `PersonalTask` добавляет `Category`.
  - Оба класса переопределяют (`override`) `TaskTypeLabel`, `ExtraInfoLabel`, `DefaultPriority` (`High` для рабочих, `Medium` для личных — видно сразу при смене типа в `AddTaskWindow`), `GetDeadlineStatus()` и `GetSummary()`.
  - В JSON класс `TaskBase` помечен `[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]` и `[JsonDerivedType(...)]`, поэтому при загрузке `tasks.json` объекты восстанавливаются как `WorkTask` и `PersonalTask`.

### Вопрос 3: «Зачем здесь интерфейс `ITaskRepository`?»
- **Где смотреть:** `ITaskRepository.cs`, `JsonTaskRepository.cs`, `TaskManager.cs`.
- `TaskManager` принимает `ITaskRepository` в конструкторе и не привязан жёстко к `System.Text.Json`. Можно легко подставить `XmlTaskRepository` или `SqliteTaskRepository` без изменений в бизнес-логике и UI.

### Вопрос 4: «Как работают события и что они дают?»
- **Где смотреть:** `TaskManager.cs` (`TaskChangedEventArgs`, `TaskAdded`, `TaskStatusChanged`, `TaskDeleted`, `TasksChanged`), `MainWindow.xaml.cs`.
- `TaskManager` ничего не знает об окнах WPF. На его события подписаны сразу два независимых обработчика: автосохранение в `TaskManager` и обновление списка со строкой статуса в `MainWindow`.

### Вопрос 5: «Как работает сохранение при первом запуске?»
- **Где смотреть:** `JsonTaskRepository.cs` (`LoadTasks()` / `CreateDemoTasks()`).
- Если файла `Data/tasks.json` ещё нет, репозиторий автоматически создаёт 5 демонстрационных задач (рабочих и личных, с разными статусами и приоритетами) и сохраняет их в JSON.
