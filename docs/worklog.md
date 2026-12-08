# Журнал разработки курсовой работы (Worklog)

**Тема:** Вариант №2. Планировщик задач (C# / WPF / .NET 8)  
**Каталог проекта:** `D:\курсовая`

---

## Этап 1. Проверка окружения, инициализация Git и структура проекта

### Проверенное окружение
- **.NET SDK:** `9.0.308` (дополнительно установлен `6.0.428`). В системе присутствуют пакеты нацеливания и `Microsoft.WindowsDesktop.App` для **.NET 8.0 (`8.0.22`)** и **.NET 9.0 (`9.0.11`)**.
- **Git:** `git version 2.55.0.windows.5` (`gh` CLI не установлен).
- **Codex CLI:** команда `codex` в `PATH` не найдена (установлено только десктопное приложение `OpenAI.Codex` / `chatgpt-desktop.exe`). Код-ревью и модульное тестирование выполняются самостоятельно средствами `.NET`.
- **Python:** интерпретатор не установлен. Для автоматической генерации итогового отчёта `.docx` предусмотрен отдельный генератор OpenXML на чистом C# (`tools/ReportGenerator`) без сторонних зависимостей.

### Принятые решения
1. **Целевая платформа `net8.0-windows` (LTS):** выбрана как долгосрочно поддерживаемая версия .NET для WPF, гарантирующая сборку и запуск как локально, так и на ПК преподавателя без установки сторонних NuGet-пакетов или UI-библиотек.
2. **Явные `<AssemblyName>` и `<RootNamespace>`:** заданы вручную как `TaskPlannerWpf`, чтобы MSBuild не формировал пространства имён по кириллическому имени родительского каталога (`курсовая`).
3. **Разделение по слоям:**
   - `Models/` — доменная иерархия задач (`TaskBase`, `WorkTask`, `PersonalTask`), перечисления статусов и приоритетов;
   - `Interfaces/` — контракт хранилища `ITaskRepository`;
   - `Data/` — реализация JSON-репозитория `JsonTaskRepository`;
   - `Events/` — пользовательский `TaskChangedEventArgs`;
   - `Services/` — бизнес-логика и управление задачами `TaskManager`;
   - `Converters/` и `Views/` — слой представления WPF.

---

## Этап 2. Реализация ядра ООП и модульное тестирование

### Созданные сущности
- **Перечисления (`Models/`):**
  - `PlannerTaskStatus` (`Planned`, `InProgress`, `Completed`, `Postponed`) — названо так во избежание конфликта с `System.Threading.Tasks.TaskStatus`.
  - `TaskPriority` (`Low = 1`, `Medium = 2`, `High = 3`, `Critical = 4`).
- **Иерархия моделей (`Models/`):**
  - `TaskBase` — абстрактный базовый класс с реализацией `INotifyPropertyChanged`, инкапсуляцией и валидацией (`Title`, `Description`, `DueDate`), защищёнными сеттерами (`Status`, `CompletedAt`), доменными методами (`StartProgress()`, `MarkCompleted()`, `Postpone()`, `ResetToPlanned()`), виртуальными/абстрактными членами (`TaskTypeLabel`, `ExtraInfoLabel`, `DefaultPriority`, `IsOverdue`, `GetDeadlineStatus()`, `GetSummary()`) и атрибутами полиморфной сериализации `[JsonPolymorphic]` / `[JsonDerivedType]`.
  - `WorkTask : TaskBase` — рабочая задача с полем `ProjectName`, приоритетом по умолчанию `High`, строгим SLA-расчётом просрочки и сводкой проекта.
  - `PersonalTask : TaskBase` — личная задача с полем `Category`, приоритетом по умолчанию `Medium` и мягкой оценкой сроков.
- **Интерфейс и хранилище (`Interfaces/`, `Data/`):**
  - `ITaskRepository` (`StoragePath`, `LoadTasks()`, `SaveTasks(...)`) — абстракция слоя хранения, позволяющая подменить JSON на XML или БД без изменений в `TaskManager` и WPF UI.
  - `JsonTaskRepository` — реализация на `System.Text.Json` с читаемой кириллицей (`UnsafeRelaxedJsonEscaping`), строковыми перечислениями и автоматической генерацией 5 демо-задач при первом запуске.
- **События и менеджер (`Events/`, `Services/`):**
  - `TaskChangedEventArgs` и перечисление `TaskChangeAction` (`Added`, `StatusChanged`, `Deleted`, `Loaded`).
  - `TaskManager` — инъекция `ITaskRepository`, события `TaskAdded`, `TaskStatusChanged`, `TaskDeleted`, `TasksChanged`, автоматическое сохранение через подписку на `TasksChanged`, фильтрация по статусу и сортировка по дате/приоритету (`TaskSortMode`).
- **Автотесты (`tests/TaskPlannerWpf.Tests/`):**
  - Написано 6 модульных тестов (инкапсуляция/валидация, полиморфизм, `INotifyPropertyChanged`, слабая связанность через `FakeTaskRepository` + события, фильтрация/сортировка, полиморфный round-trip `JsonTaskRepository`). Все 6 тестов пройдены (0 ошибок, 0 предупреждений сборки).

---

## Этап 3. Реализация графического интерфейса WPF

### Реализованные компоненты (`Converters/`, `Views/`, `App.xaml`)
- **`Converters/TaskDisplayConverters.cs`:** набор чистых WPF-конвертеров (`IValueConverter`) без сторонних UI-фреймворков для отображения русских названий статусов и приоритетов, цветовых бейджей (`Рабочая` / `Личная`, статусы, приоритеты), подсветки просроченных задач и управления видимостью блоков.
- **`App.xaml`:** единая светлая палитра приложения, стили кнопок (`PrimaryButtonStyle`, `SecondaryButtonStyle`, `SuccessButtonStyle`, `WarningButtonStyle`, `PurpleButtonStyle`, `DangerButtonStyle`), полей ввода, `ComboBox` и бейджей.
- **`Views/MainWindow.xaml` / `.cs`:**
  - шапка со счётчиками (`Всего`, `В процессе`, `Выполнено`, `Просрочено`) и кнопкой `+ Добавить задачу`;
  - панель с `ComboBox` фильтрации по статусу («Все», «Запланировано», «В процессе», «Выполнено», «Отложено») и `ComboBox` сортировки (по сроку и по приоритету);
  - список карточек задач (`ListBox`) и панель подробного просмотра выбранной задачи;
  - кнопки смены статуса (`В процессе`, `Выполнено`, `Отложено`) через доменные методы `TaskManager` и удаления задачи с диалогом подтверждения `MessageBox`;
  - нижняя строка состояния, обновляемая по событиям `TaskManager` (`TaskAdded`, `TaskStatusChanged`, `TaskDeleted`, `TasksChanged`).
- **`Views/AddTaskWindow.xaml` / `.cs`:** модальное окно добавления задачи с выбором типа (`WorkTask` или `PersonalTask`), автоматической подстановкой полиморфного `DefaultPriority`, переключением подписи «Проект / Категория» и inline-валидацией доменной модели.
- **`Views/JsonPreviewWindow.xaml` / `.cs`:** окно просмотра реального содержимого файла `tasks.json` для демонстрации полиморфной сериализации (`$type`).
- **Проверка:** решение `TaskPlannerWpf.sln` собрано без ошибок и предупреждений (`0` warnings, `0` errors), все 6 модульных тестов успешно пройдены.

---

## Этап 4. Скриншот-верификация и доработка интерфейса

### Выполненные шаги
- Создан вспомогательный инструмент `tools/ScreenshotRunner` (`net8.0-windows`, `UseWPF=true`), который запускает реальные окна `MainWindow`, `AddTaskWindow` и `JsonPreviewWindow` со стилями `App.xaml` на временном файле `tasks.json` и сохраняет 5 PNG-снимков в `docs/screenshots/`.
- В процессе первой проверки выявлен и устранён дефект инициализации `AddTaskWindow.TaskTypeRadio_Checked` (проверка `!IsInitialized` до загрузки дочерних контролов).
- Доработана вёрстка карточки задачи в `MainWindow.xaml` (высота окна `790`, компактные отступы) и порядок демо-задач в `JsonTaskRepository.cs`, чтобы на предпросмотре JSON сразу были видны оба полиморфных типа (`"$type": "work"` и `"$type": "personal"`).
- Все 5 скриншотов проверены визуально:
  1. `docs/screenshots/01_main_window.png` — стартовое окно с 5 демо-задачами.
  2. `docs/screenshots/02_add_task_dialog.png` — диалог добавления новой задачи (`WorkTask`).
  3. `docs/screenshots/03_filter_and_sort.png` — фильтрация по статусу «Запланировано» и сортировка по приоритету.
  4. `docs/screenshots/04_status_changed.png` — смена статусов на «Выполнено» и «Отложено» с обновлением счётчиков и строки событий.
  5. `docs/screenshots/05_delete_and_json.png` — состояние после удаления задачи, повторной загрузки из `tasks.json` и окно просмотра полиморфного JSON.

---

## Этап 5. Оформление README и шпаргалки к защите

- Подготовлен `README.md` с описанием функционала Варианта №2, таблицей ООП-принципов, структурой проекта, командами сборки/запуска/тестирования и ссылками на скриншоты.
- Подготовлена шпаргалка к защите `docs/defense_notes.md` с краткой речью и подробными ответами на вопросы преподавателя со ссылками на классы, интерфейсы, события и методы проекта.

---

## Этап 6. Генератор отчёта `.docx` по ГОСТу и финальная проверка

- Создана конфигурация метаданных `docs/report_config.json` (реквизиты титульного листа и ссылка на GitHub), позволяющая пересобрать отчёт одной командой после заполнения персональных данных.
- Реализован генератор `tools/ReportGenerator` на чистом C# (`.NET 8`, `ZipArchive` + `XDocument`, без Python и сторонних NuGet-пакетов), формирующий файл `docs/Курсовая_отчет.docx` в строгом соответствии со схемой OpenXML и ГОСТом (Times New Roman 14 пт, интервал 1.5, поля 3 / 1.5 / 2 / 2 см, абзацный отступ 1.25 см, нумерация страниц со 2-й).
- В отчёт включены все обязательные разделы методички: титульный лист, постановка задания и вариант №2, краткое описание архитектуры и аргументация ООП/интерфейсов/событий, 5 встроенных скриншотов с подписями и пояснениями, а также выводы.
- Выполнена автоматическая валидация структуры `.docx` (проверены все 8 XML/RELS-частей и все 5 встроенных PNG-изображений), финальная сборка `TaskPlannerWpf.sln` (0 предупреждений, 0 ошибок) и повторный прогон модульных тестов (6 из 6 пройдены).

---

## Упрощение структуры решения (по запросу пользователя)

- Удалены вспомогательные проекты (`tests/`, `tools/ScreenshotRunner`, `tools/ReportGenerator`) и лишняя вложенность `src/`, чтобы в обозревателе решений Visual Studio оставался **один чистый WPF-проект** `TaskPlannerWpf`.
- Убраны однофайловые папки (`Converters/`, `Interfaces/`, `Data/`, `Events/`, `Services/`, `Views/`): оставлена только папка `Models/` (5 файлов моделей), остальные классы и окна расположены в корне `TaskPlannerWpf/`.
- Пересоздан файл решения `TaskPlannerWpf.sln` только с проектом `TaskPlannerWpf\TaskPlannerWpf.csproj`.

---

## Приведение кода к стилю учебных лабораторных работ

- Убраны `TaskConverters.cs`, `INotifyPropertyChanged`, сложные `ControlTemplate` в `App.xaml` и папка `Models/`.
- Все файлы проекта `TaskPlannerWpf` размещены плоско и лаконично (`TaskBase.cs`, `WorkTask.cs`, `PersonalTask.cs`, `ITaskRepository.cs`, `JsonTaskRepository.cs`, `TaskManager.cs`, `MainWindow.xaml/.cs`, `AddTaskWindow.xaml/.cs`), в стиле Лаб 1–4.
- Интерфейс обновляется напрямую через `RefreshTasksList()` и `ShowSelectedTaskInfo()`, при этом полностью сохранены инкапсуляция, наследование/полиморфизм, интерфейс `ITaskRepository` и события `TaskManager`.

---

## Перенос дизайна Material 3 Expressive из Figma в WPF

- Перенесены все 3 экрана из Figma (`MainWindow`, `AddTaskWindow`, `DeleteTaskWindow`) на чистый WPF (`.NET 8`, без сторонних UI-библиотек и без `IValueConverter`).
- В `App.xaml` добавлены цветовые токены Material 3 Expressive (`#F7F2FA`, `#F3EDF7`, `#ECE6F0`, `#6750A4`, `#EADDFF`, `#E8DEF8`, `#FFD8E4`, `#F9DEDC`) и стили кнопок (`M3FilledButton`, `M3TonalButton`, `M3OutlinedButton`, `M3TextButton`, `M3ExtendedFab`), чипов (`M3FilterChip`), списков (`M3PillComboBox`, `M3OutlinedComboBox`) и полей ввода (`M3OutlinedTextBox`).
- В `MainWindow` синхронизированы M3 Filter Chips и обязательный по ТЗ `ComboBox` фильтрации по статусу (`StatusFilterBox`), добавлена карточка задачи, 4 pill-кнопки действий и кастомное окно подтверждения удаления `DeleteTaskWindow`.
- Выполнена сборка (`0` предупреждений, `0` ошибок) и визуальная проверка всех трёх живых окон WPF.

---

## Обновление скриншотов Material 3 и переработка отчёта по ГОСТу

- Увеличена ширина `StatusFilterBox` (`204`) и `SortModeBox` (`292`) в `MainWindow.xaml`, чтобы длинные пункты («Статус: Запланировано», «Сортировка: По приоритету (важные)») отображались полностью без обрезки.
- Пересняты и визуально проверены все 5 скриншотов нового интерфейса Material 3 Expressive (`docs/screenshots/01_main_window.png` .. `05_delete_and_json.png`).
- В `docs/report_config.json` добавлена актуальная ссылка на репозиторий GitHub (`https://github.com/satt1r/TaskPlannerWpf`).
- Пересобран и провалидирован отчёт `docs/Курсовая_отчет.docx` в расширенной структуре ГОСТ 7.32-2017: Титульный лист, автообновляемое Содержание (TOC), Введение, Главы 1–3 (с таблицей архитектуры и 5 актуальными скриншотами), Заключение (выводы) и Список использованной литературы (8 источников).
