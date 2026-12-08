using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace ReportGenerator;

internal static class Program
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Wp = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing";
    private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace Pic = "http://schemas.openxmlformats.org/drawingml/2006/picture";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Ct = "http://schemas.openxmlformats.org/package/2006/content-types";
    private static readonly XNamespace Cp = "http://schemas.openxmlformats.org/package/2006/metadata/core-properties";
    private static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace Dcterms = "http://purl.org/dc/terms/";
    private static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";
    private static readonly XNamespace Ep = "http://schemas.openxmlformats.org/officeDocument/2006/extended-properties";

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        string rootDir = args.Length > 0
            ? Path.GetFullPath(args[0])
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

        string docsDir = Path.Combine(rootDir, "docs");
        string screenshotsDir = Path.Combine(docsDir, "screenshots");
        string configPath = Path.Combine(docsDir, "report_config.json");
        string outputDocxPath = Path.Combine(docsDir, "Курсовая_отчет.docx");

        ReportConfig config = LoadConfig(configPath);
        List<ScreenshotSpec> screenshots = new()
        {
            new("01_main_window.png", "rId3", 1,
                "Рисунок 1 — Главное окно приложения «Планировщик задач» после первого запуска и автоматической загрузки демонстрационных задач"),
            new("02_add_task_dialog.png", "rId4", 2,
                "Рисунок 2 — Модальное диалоговое окно добавления новой задачи с выбором типа (WorkTask / PersonalTask) и валидацией"),
            new("03_filter_and_sort.png", "rId5", 3,
                "Рисунок 3 — Работа фильтрации по статусу («Запланировано») и сортировки по убыванию приоритета"),
            new("04_status_changed.png", "rId6", 4,
                "Рисунок 4 — Обновление статусов задач («Выполнено», «Отложено»), счётчиков в шапке и журнала событий в нижней панели"),
            new("05_delete_and_json.png", "rId7", 5,
                "Рисунок 5 — Состояние списка после удаления задачи и повторного запуска (сверху) и полиморфный JSON-файл с дискриминатором $type (снизу)")
        };

        foreach (ScreenshotSpec spec in screenshots)
        {
            string fullPath = Path.Combine(screenshotsDir, spec.FileName);
            if (!File.Exists(fullPath))
            {
                Console.Error.WriteLine($"Не найден файл скриншота: {fullPath}");
                return 1;
            }
        }

        if (File.Exists(outputDocxPath))
        {
            File.Delete(outputDocxPath);
        }

        using (FileStream fs = File.Create(outputDocxPath))
        using (var archive = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            WriteXmlEntry(archive, "[Content_Types].xml", BuildContentTypes());
            WriteXmlEntry(archive, "_rels/.rels", BuildRootRels());
            WriteXmlEntry(archive, "docProps/core.xml", BuildCoreProps(config));
            WriteXmlEntry(archive, "docProps/app.xml", BuildAppProps());
            WriteXmlEntry(archive, "word/styles.xml", BuildStyles());
            WriteXmlEntry(archive, "word/footer1.xml", BuildFooter());
            WriteXmlEntry(archive, "word/_rels/document.xml.rels", BuildDocumentRels(screenshots));

            foreach (ScreenshotSpec spec in screenshots)
            {
                string fullPath = Path.Combine(screenshotsDir, spec.FileName);
                ZipArchiveEntry mediaEntry = archive.CreateEntry($"word/media/image{spec.Index}.png", CompressionLevel.Optimal);
                using Stream entryStream = mediaEntry.Open();
                using FileStream imgStream = File.OpenRead(fullPath);
                imgStream.CopyTo(entryStream);
            }

            WriteXmlEntry(archive, "word/document.xml", BuildDocument(config, screenshots, screenshotsDir));
        }

        Console.WriteLine($"Отчёт успешно сформирован: {outputDocxPath}");
        return 0;
    }

    private static ReportConfig LoadConfig(string configPath)
    {
        if (!File.Exists(configPath))
        {
            return new ReportConfig();
        }

        string json = File.ReadAllText(configPath, Encoding.UTF8);
        return JsonSerializer.Deserialize<ReportConfig>(json) ?? new ReportConfig();
    }

    private static void WriteXmlEntry(ZipArchive archive, string entryPath, XDocument document)
    {
        ZipArchiveEntry entry = archive.CreateEntry(entryPath, CompressionLevel.Optimal);
        using Stream stream = entry.Open();
        using var writer = new StreamWriter(stream, Utf8NoBom);
        document.Save(writer, SaveOptions.DisableFormatting);
    }

    private static XDocument BuildContentTypes()
    {
        return new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(Ct + "Types",
                new XElement(Ct + "Default",
                    new XAttribute("Extension", "rels"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(Ct + "Default",
                    new XAttribute("Extension", "xml"),
                    new XAttribute("ContentType", "application/xml")),
                new XElement(Ct + "Default",
                    new XAttribute("Extension", "png"),
                    new XAttribute("ContentType", "image/png")),
                new XElement(Ct + "Override",
                    new XAttribute("PartName", "/word/document.xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml")),
                new XElement(Ct + "Override",
                    new XAttribute("PartName", "/word/styles.xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml")),
                new XElement(Ct + "Override",
                    new XAttribute("PartName", "/word/footer1.xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml")),
                new XElement(Ct + "Override",
                    new XAttribute("PartName", "/docProps/core.xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-package.core-properties+xml")),
                new XElement(Ct + "Override",
                    new XAttribute("PartName", "/docProps/app.xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.extended-properties+xml"))
            ));
    }

    private static XDocument BuildRootRels()
    {
        return new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(Rel + "Relationships",
                new XElement(Rel + "Relationship",
                    new XAttribute("Id", "rId1"),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                    new XAttribute("Target", "word/document.xml")),
                new XElement(Rel + "Relationship",
                    new XAttribute("Id", "rId2"),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties"),
                    new XAttribute("Target", "docProps/core.xml")),
                new XElement(Rel + "Relationship",
                    new XAttribute("Id", "rId3"),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties"),
                    new XAttribute("Target", "docProps/app.xml"))
            ));
    }

    private static XDocument BuildCoreProps(ReportConfig config)
    {
        string nowIso = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
        return new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(Cp + "coreProperties",
                new XAttribute(XNamespace.Xmlns + "cp", Cp),
                new XAttribute(XNamespace.Xmlns + "dc", Dc),
                new XAttribute(XNamespace.Xmlns + "dcterms", Dcterms),
                new XAttribute(XNamespace.Xmlns + "xsi", Xsi),
                new XElement(Dc + "title", config.WorkTitle),
                new XElement(Dc + "creator", config.StudentName),
                new XElement(Cp + "lastModifiedBy", config.StudentName),
                new XElement(Dcterms + "created", new XAttribute(Xsi + "type", "dcterms:W3CDTF"), nowIso),
                new XElement(Dcterms + "modified", new XAttribute(Xsi + "type", "dcterms:W3CDTF"), nowIso)
            ));
    }

    private static XDocument BuildAppProps()
    {
        return new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(Ep + "Properties",
                new XAttribute(XNamespace.Xmlns + "ep", Ep),
                new XElement(Ep + "Application", "ReportGenerator (.NET 8 OpenXML)")
            ));
    }

    private static XDocument BuildStyles()
    {
        return new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(W + "styles",
                new XAttribute(XNamespace.Xmlns + "w", W),
                new XElement(W + "docDefaults",
                    new XElement(W + "rPrDefault",
                        new XElement(W + "rPr",
                            new XElement(W + "rFonts",
                                new XAttribute(W + "ascii", "Times New Roman"),
                                new XAttribute(W + "hAnsi", "Times New Roman"),
                                new XAttribute(W + "cs", "Times New Roman")),
                            new XElement(W + "sz", new XAttribute(W + "val", "28")),
                            new XElement(W + "szCs", new XAttribute(W + "val", "28"))
                        )),
                    new XElement(W + "pPrDefault",
                        new XElement(W + "pPr",
                            new XElement(W + "spacing",
                                new XAttribute(W + "after", "120"),
                                new XAttribute(W + "line", "360"),
                                new XAttribute(W + "lineRule", "auto"))
                        ))
                ),
                new XElement(W + "style",
                    new XAttribute(W + "type", "paragraph"),
                    new XAttribute(W + "default", "1"),
                    new XAttribute(W + "styleId", "Normal"),
                    new XElement(W + "name", new XAttribute(W + "val", "Normal"))
                )
            ));
    }

    private static XDocument BuildFooter()
    {
        static XElement PageNumRPr() => new(W + "rPr",
            new XElement(W + "rFonts",
                new XAttribute(W + "ascii", "Times New Roman"),
                new XAttribute(W + "hAnsi", "Times New Roman"),
                new XAttribute(W + "cs", "Times New Roman")),
            new XElement(W + "sz", new XAttribute(W + "val", "24")),
            new XElement(W + "szCs", new XAttribute(W + "val", "24")));

        return new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(W + "ftr",
                new XAttribute(XNamespace.Xmlns + "w", W),
                new XElement(W + "p",
                    new XElement(W + "pPr",
                        new XElement(W + "spacing", new XAttribute(W + "after", "0"), new XAttribute(W + "line", "240"), new XAttribute(W + "lineRule", "auto")),
                        new XElement(W + "jc", new XAttribute(W + "val", "center"))
                    ),
                    new XElement(W + "r", PageNumRPr(), new XElement(W + "fldChar", new XAttribute(W + "fldCharType", "begin"))),
                    new XElement(W + "r", PageNumRPr(), new XElement(W + "instrText", new XAttribute(XNamespace.Xml + "space", "preserve"), " PAGE ")),
                    new XElement(W + "r", PageNumRPr(), new XElement(W + "fldChar", new XAttribute(W + "fldCharType", "separate"))),
                    new XElement(W + "r", PageNumRPr(), new XElement(W + "t", "2")),
                    new XElement(W + "r", PageNumRPr(), new XElement(W + "fldChar", new XAttribute(W + "fldCharType", "end")))
                )
            ));
    }

    private static XDocument BuildDocumentRels(IEnumerable<ScreenshotSpec> screenshots)
    {
        var rels = new XElement(Rel + "Relationships",
            new XElement(Rel + "Relationship",
                new XAttribute("Id", "rId1"),
                new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"),
                new XAttribute("Target", "styles.xml")),
            new XElement(Rel + "Relationship",
                new XAttribute("Id", "rId2"),
                new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer"),
                new XAttribute("Target", "footer1.xml"))
        );

        foreach (ScreenshotSpec spec in screenshots)
        {
            rels.Add(new XElement(Rel + "Relationship",
                new XAttribute("Id", spec.RelId),
                new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/image"),
                new XAttribute("Target", $"media/image{spec.Index}.png")));
        }

        return new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), rels);
    }

    private static XDocument BuildDocument(
        ReportConfig config,
        IReadOnlyList<ScreenshotSpec> screenshots,
        string screenshotsDir)
    {
        var body = new XElement(W + "body");

        // ==================== ТИТУЛЬНЫЙ ЛИСТ ====================
        body.Add(TitleParagraph("МИНИСТЕРСТВО ЦИФРОВОГО РАЗВИТИЯ, СВЯЗИ И МАССОВЫХ КОММУНИКАЦИЙ РОССИЙСКОЙ ФЕДЕРАЦИИ", 24, bold: false, spaceAfter: 60));
        body.Add(TitleParagraph(config.University, 26, bold: true, spaceAfter: 120));
        body.Add(TitleParagraph($"Факультет / Институт: {config.Faculty}", 24, bold: false, spaceAfter: 40));
        body.Add(TitleParagraph($"Кафедра: {config.Department}", 24, bold: false, spaceAfter: 900));

        body.Add(TitleParagraph("КУРСОВАЯ РАБОТА", 36, bold: true, spaceAfter: 140));
        body.Add(TitleParagraph($"по дисциплине «{config.Discipline}»", 28, bold: false, spaceAfter: 140));
        body.Add(TitleParagraph("Тема: «Вариант №2. Планировщик задач (WPF / ООП)»", 28, bold: true, spaceAfter: 1100));

        body.Add(CreateSignatureTable(config));
        body.Add(EmptyParagraph(spaceAfter: 1400));
        body.Add(TitleParagraph(config.CityYear, 28, bold: false, spaceAfter: 0));

        // ==================== 1. ПОСТАНОВКА ЗАДАНИЯ И ВАРИАНТ ====================
        body.Add(Heading1("1. ПОСТАНОВКА ЗАДАНИЯ И ВАРИАНТ РАБОТЫ", pageBreakBefore: true));

        body.Add(BodyParagraph(
            "Целью курсовой работы является разработка настольного Windows-приложения на платформе WPF (Windows Presentation Foundation) " +
            "с применением объектно-ориентированного программирования (ООП), изученного за семестр. В качестве предметной области " +
            "выбран Вариант №2 — «Планировщик задач», предназначенный для учёта, упорядочивания и контроля выполнения пользовательских задач."));

        body.Add(BodyParagraph(
            "В соответствии с методическими требованиями и критериями оценки «Отлично» приложение должно обеспечивать следующий обязательный функционал:"));

        body.Add(BulletParagraph("Отображение списка задач в главном окне с возможностью сортировки по дате (сроку выполнения) и по приоритету."));
        body.Add(BulletParagraph("Фильтрация списка задач с помощью выпадающего списка ComboBox по статусу («Все», «Запланировано», «В процессе», «Выполнено», «Отложено»)."));
        body.Add(BulletParagraph("Добавление новой задачи через отдельное модальное диалоговое окно с указанием типа задачи, заголовка, описания, срока выполнения, приоритета и дополнительного атрибута."));
        body.Add(BulletParagraph("Изменение статуса выбранной задачи (отметка как «В процессе», «Выполнено» или «Отложено») с мгновенным обновлением списка и сводных счётчиков."));
        body.Add(BulletParagraph("Удаление выбранной задачи из списка с обязательным диалогом подтверждения."));
        body.Add(BulletParagraph("Сохранение всех задач в файл JSON и автоматическая загрузка при старте приложения (при отсутствии файла — инициализация набором из 5 демонстрационных задач)."));

        body.Add(BodyParagraph(
            "Дополнительные архитектурные требования на оценку «Отлично»: применение классов с инкапсуляцией и валидацией, " +
            "наследования и полиморфизма, собственных интерфейсов и событийной модели с аргументацией выбора каждого инструмента, " +
            "публикация исходного кода на GitHub и оформление электронного отчёта."));

        // ==================== 2. КРАТКОЕ ОПИСАНИЕ РАБОТЫ ====================
        body.Add(Heading1("2. КРАТКОЕ ОПИСАНИЕ РАБОТЫ"));

        body.Add(BodyParagraph(
            "Приложение разработано на языке C# с использованием платформы .NET 8 (целевая среда net8.0-windows) и чистого WPF " +
            "без подключения сторонних UI-фреймворков. Отказ от внешних визуальных пакетов гарантирует автономную сборку и запуск " +
            "проекта на любом компьютере с установленным .NET 8 SDK или Desktop Runtime. Для сериализации данных использована встроенная " +
            "библиотека System.Text.Json."));

        body.Add(BodyParagraph(
            "Архитектура решения TaskPlannerWpf.sln построена по принципу разделения ответственности (слои Models, Interfaces, Data, " +
            "Events, Services, Converters и Views). Основные программные сущности представлены в таблице 1."));

        body.Add(CreateArchitectureTable());

        body.Add(Heading2("2.1. Классы, инкапсуляция и доменные методы"));
        body.Add(BodyParagraph(
            "В базовом абстрактном классе TaskBase (файл Models/TaskBase.cs) реализована строгая инкапсуляция состояния: закрытые поля " +
            "_title, _description, _dueDate, _priority, _status и _completedAt защищены от некорректных изменений. В сеттерах свойств " +
            "Title, Description и DueDate выполняется нормализация и проверка ограничений (непустой заголовок до 120 символов, описание до 1000 символов, " +
            "валидная дата срока), при нарушении которых выбрасываются ArgumentException или ArgumentOutOfRangeException."));
        body.Add(BodyParagraph(
            "Свойства Status и CompletedAt имеют модификатор protected set: графический интерфейс не может произвольно перезаписать статус. " +
            "Переход между состояниями выполняется исключительно через доменные методы StartProgress(), MarkCompleted(), Postpone() и ResetToPlanned(), " +
            "которые автоматически поддерживают целостность даты завершения CompletedAt и уведомляют интерфейс об изменении вычисляемых свойств."));

        body.Add(Heading2("2.2. Наследование, полиморфизм и JSON-сериализация"));
        body.Add(BodyParagraph(
            "От абстрактного класса TaskBase унаследованы два конкретных класса: WorkTask (рабочая задача с полем ProjectName) и PersonalTask " +
            "(личная задача с полем Category). Каждый наследник переопределяет абстрактные и виртуальные члены: TaskTypeLabel, ExtraInfoLabel, " +
            "DefaultPriority (высокий для рабочих и средний для личных), GetSummary() и GetDeadlineStatus(). В частности, рабочие задачи " +
            "используют строгий контроль сроков («Просрочено (критично)», «Срочно (≤ 2 дн.)», «В графике»), а личные — более мягкую шкалу оценки."));
        body.Add(BodyParagraph(
            "Наглядность наследования в UI подчёркнута в окне AddTaskWindow: при переключении типа задачи автоматически меняется приоритет по умолчанию " +
            "и подпись дополнительного поля («Проект» / «Категория»). Для корректного сохранения иерархии в JSON класс TaskBase снабжён атрибутами " +
            "[JsonPolymorphic(TypeDiscriminatorPropertyName = \"$type\")] и [JsonDerivedType], благодаря чему в файле tasks.json сохраняются " +
            "маркеры \"$type\": \"work\" и \"$type\": \"personal\", а при повторной загрузке восстанавливаются исходные типы объектов."));

        body.Add(Heading2("2.3. Интерфейсы и слабая связанность"));
        body.Add(BodyParagraph(
            "В проекте применены два ключевых интерфейса. Собственный интерфейс ITaskRepository (LoadTasks(), SaveTasks()) отделяет бизнес-логику " +
            "TaskManager от формата хранения данных. Класс TaskManager получает ITaskRepository через конструктор (внедрение зависимостей), поэтому " +
            "замена JsonTaskRepository на XmlTaskRepository или базу данных SQLite не требует правки ни логики менеджера, ни кода окон WPF. " +
            "Для автоматического тестирования в проекте тестов аналогичным образом подставляется FakeTaskRepository в памяти."));
        body.Add(BodyParagraph(
            "Стандартный интерфейс INotifyPropertyChanged в классе TaskBase обеспечивает реактивность привязок WPF: при вызове доменных методов " +
            "список карточек и панель детального просмотра мгновенно обновляют статус, бейджи, оценку срока и время завершения."));

        body.Add(Heading2("2.4. Событийная модель TaskManager"));
        body.Add(BodyParagraph(
            "Для слабой связанности между бизнес-логикой и пользовательским интерфейсом в классе TaskManager объявлены события TaskAdded, " +
            "TaskStatusChanged, TaskDeleted и обобщающее событие TasksChanged с пользовательским классом аргументов TaskChangedEventArgs " +
            "(содержит тип действия, ссылку на задачу, предыдущий и новый статус, отметку времени и текстовое описание)."));
        body.Add(BodyParagraph(
            "На события подписаны сразу два независимых механизма: внутренний обработчик автосохранения в TaskManager (вызывает Save() через ITaskRepository " +
            "при любом изменении, кроме начальной загрузки) и главное окно MainWindow (перерисовывает отфильтрованный список, обновляет счётчики в шапке " +
            "и выводит журнал последнего действия в нижней строке состояния)."));

        body.Add(Heading2("2.5. Модульное тестирование и ссылка на репозиторий"));
        body.Add(BodyParagraph(
            "Корректность работы ядра проверена 6 автоматизированными модульными тестами в проекте TaskPlannerWpf.Tests: тестируются инкапсуляция " +
            "и валидация полей, полиморфное поведение WorkTask и PersonalTask, уведомления INotifyPropertyChanged, события TaskManager с подменой " +
            "репозитория, фильтрация и сортировка, а также полный цикл сохранения и повторной загрузки из JSON. Все 6 тестов пройдены успешно."));
        body.Add(BodyParagraph($"Исходный код проекта и история поэтапных коммитов размещены в репозитории GitHub: {config.GitHubUrl}"));

        // ==================== 3. РЕЗУЛЬТАТЫ РАБОТЫ ====================
        body.Add(Heading1("3. РЕЗУЛЬТАТЫ РАБОТЫ"));

        body.Add(BodyParagraph(
            "Проверка работоспособности приложения выполнена на всех сценариях, предусмотренных техническим заданием. " +
            "Ниже приведены экранные формы приложения, зафиксированные в ходе тестирования."));

        string[] descriptions =
        {
            "При первом запуске при отсутствии файла tasks.json репозиторий JsonTaskRepository автоматически формирует 5 демонстрационных задач " +
            "(рабочие и личные, в разных статусах и приоритетах). В главном окне отображаются сводные счётчики, фильтры, список карточек слева " +
            "и подробная карточка выбранной задачи справа с кнопками смены статуса и удаления.",

            "Нажатие кнопки «+ Добавить задачу» открывает диалоговое окно AddTaskWindow. Переключение типа задачи между WorkTask и PersonalTask " +
            "демонстрирует работу наследования: автоматически подставляется полиморфный приоритет по умолчанию и меняется подпись специфичного поля.",

            "После добавления новой задачи с критическим приоритетом выполнена фильтрация списка через ComboBox по статусу «Запланировано» " +
            "и сортировка по убыванию приоритета. В нижней строке состояния отразилось событие добавления задачи TaskAdded.",

            "С помощью кнопок карточки задачи статусы двух задач переведены в «Выполнено» и «Отложено». Счётчики в шапке окна обновились " +
            "автоматически, у выполненной задачи зафиксирована дата завершения, а в строке состояния отобразилось событие TaskStatusChanged.",

            "После подтверждённого удаления задачи и повторного создания менеджера задач из файла tasks.json все изменения сохранились на диске. " +
            "Встроенное окно просмотра JSON подтверждает читаемую кодировку UTF-8 и наличие полиморфных дискриминаторов \"$type\": \"work\" и \"$type\": \"personal\"."
        };

        for (int i = 0; i < screenshots.Count; i++)
        {
            body.Add(BodyParagraph(descriptions[i]));
            body.Add(CreateImageParagraph(screenshots[i], Path.Combine(screenshotsDir, screenshots[i].FileName)));
            body.Add(CaptionParagraph(screenshots[i].Caption));
        }

        // ==================== 4. ВЫВОДЫ ====================
        body.Add(Heading1("4. ВЫВОДЫ"));

        body.Add(BodyParagraph(
            "В ходе выполнения курсовой работы спроектировано, реализовано и протестировано настольное WPF-приложение «Планировщик задач» " +
            "(Вариант №2) на платформе .NET 8. Все требования технического задания выполнены в полном объёме: реализованы отображение и сортировка " +
            "задач по сроку и приоритету, фильтрация по статусу через ComboBox, диалог добавления новых задач, изменение статусов, удаление " +
            "с подтверждением и постоянное хранение данных в формате JSON."));

        body.Add(BodyParagraph(
            "Архитектура приложения соответствует всем критериям оценки «Отлично»: применены инкапсуляция с доменной валидацией, иерархия " +
            "наследования TaskBase → WorkTask / PersonalTask с полиморфным поведением и сериализацией, интерфейсы ITaskRepository и " +
            "INotifyPropertyChanged, а также событийная модель TaskManager. Разделение слоёв и подтверждённое автотестами ядро позволяют в дальнейшем " +
            "без переработки интерфейса добавить поиск по тексту, напоминания о сроках или перенести хранение задач в базу данных SQLite."));

        body.Add(new XElement(W + "sectPr",
            new XElement(W + "footerReference",
                new XAttribute(W + "type", "default"),
                new XAttribute(R + "id", "rId2")),
            new XElement(W + "pgSz",
                new XAttribute(W + "w", "11906"),
                new XAttribute(W + "h", "16838")),
            new XElement(W + "pgMar",
                new XAttribute(W + "top", "1134"),
                new XAttribute(W + "right", "851"),
                new XAttribute(W + "bottom", "1134"),
                new XAttribute(W + "left", "1701"),
                new XAttribute(W + "header", "709"),
                new XAttribute(W + "footer", "709"),
                new XAttribute(W + "gutter", "0")),
            new XElement(W + "titlePg")
        ));

        return new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(W + "document",
                new XAttribute(XNamespace.Xmlns + "w", W),
                new XAttribute(XNamespace.Xmlns + "r", R),
                new XAttribute(XNamespace.Xmlns + "wp", Wp),
                new XAttribute(XNamespace.Xmlns + "a", A),
                new XAttribute(XNamespace.Xmlns + "pic", Pic),
                body));
    }

    private static XElement CreateSignatureTable(ReportConfig config)
    {
        var table = new XElement(W + "tbl",
            new XElement(W + "tblPr",
                new XElement(W + "tblW", new XAttribute(W + "w", "9354"), new XAttribute(W + "type", "dxa")),
                new XElement(W + "tblBorders",
                    new XElement(W + "top", new XAttribute(W + "val", "none")),
                    new XElement(W + "left", new XAttribute(W + "val", "none")),
                    new XElement(W + "bottom", new XAttribute(W + "val", "none")),
                    new XElement(W + "right", new XAttribute(W + "val", "none")),
                    new XElement(W + "insideH", new XAttribute(W + "val", "none")),
                    new XElement(W + "insideV", new XAttribute(W + "val", "none"))
                )
            ),
            new XElement(W + "tblGrid",
                new XElement(W + "gridCol", new XAttribute(W + "w", "4677")),
                new XElement(W + "gridCol", new XAttribute(W + "w", "4677"))
            )
        );

        table.Add(CreateNoBorderRow(
            "",
            $"Выполнил: студент гр. {config.Group}\n{config.StudentName}"));
        table.Add(CreateNoBorderRow(
            "",
            $"Проверил: {config.TeacherName}"));

        return table;
    }

    private static XElement CreateNoBorderRow(string leftText, string rightText)
    {
        return new XElement(W + "tr",
            CreateSimpleCell(leftText, 4677, bold: false, shadeHex: null, fontSizeHalfPt: 26),
            CreateSimpleCell(rightText, 4677, bold: false, shadeHex: null, fontSizeHalfPt: 26)
        );
    }

    private static XElement CreateArchitectureTable()
    {
        var table = new XElement(W + "tbl",
            new XElement(W + "tblPr",
                new XElement(W + "tblW", new XAttribute(W + "w", "9354"), new XAttribute(W + "type", "dxa")),
                new XElement(W + "tblBorders",
                    new XElement(W + "top", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", "4"), new XAttribute(W + "color", "64748B")),
                    new XElement(W + "left", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", "4"), new XAttribute(W + "color", "64748B")),
                    new XElement(W + "bottom", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", "4"), new XAttribute(W + "color", "64748B")),
                    new XElement(W + "right", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", "4"), new XAttribute(W + "color", "64748B")),
                    new XElement(W + "insideH", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", "4"), new XAttribute(W + "color", "94A3B8")),
                    new XElement(W + "insideV", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", "4"), new XAttribute(W + "color", "94A3B8"))
                ),
                new XElement(W + "tblCellMar",
                    new XElement(W + "top", new XAttribute(W + "w", "70"), new XAttribute(W + "type", "dxa")),
                    new XElement(W + "left", new XAttribute(W + "w", "110"), new XAttribute(W + "type", "dxa")),
                    new XElement(W + "bottom", new XAttribute(W + "w", "70"), new XAttribute(W + "type", "dxa")),
                    new XElement(W + "right", new XAttribute(W + "w", "110"), new XAttribute(W + "type", "dxa"))
                )
            ),
            new XElement(W + "tblGrid",
                new XElement(W + "gridCol", new XAttribute(W + "w", "2500")),
                new XElement(W + "gridCol", new XAttribute(W + "w", "2354")),
                new XElement(W + "gridCol", new XAttribute(W + "w", "4500"))
            )
        );

        table.Add(CreateTableRow("Компонент / Класс", "Слой / Роль", "Назначение в архитектуре", header: true));
        table.Add(CreateTableRow("TaskBase", "Models (abstract)", "Базовая модель задачи: валидация, доменные методы смены статуса, INotifyPropertyChanged, [JsonPolymorphic]."));
        table.Add(CreateTableRow("WorkTask, PersonalTask", "Models (наследники)", "Специализация рабочих (ProjectName) и личных (Category) задач; переопределяют приоритет по умолчанию, сводку и оценку срока."));
        table.Add(CreateTableRow("PlannerTaskStatus, TaskPriority", "Models (enum)", "Типизированные перечисления статусов и приоритетов задач."));
        table.Add(CreateTableRow("ITaskRepository", "Interfaces", "Контракт хранилища (LoadTasks, SaveTasks) для подмены формата данных без правки UI."));
        table.Add(CreateTableRow("JsonTaskRepository", "Data", "Реализация ITaskRepository на System.Text.Json с полиморфной сериализацией и генерацией 5 демо-задач."));
        table.Add(CreateTableRow("TaskChangedEventArgs", "Events", "Аргументы событий изменения задач (действие, задача, старый/новый статус, время, сообщение)."));
        table.Add(CreateTableRow("TaskManager", "Services", "Управление списком, фильтрация, сортировка, события (TaskAdded, TaskStatusChanged, TaskDeleted, TasksChanged) и автосохранение."));
        table.Add(CreateTableRow("MainWindow, AddTaskWindow, JsonPreviewWindow", "Views (WPF)", "Графический интерфейс, модальный диалог создания задачи, окно предпросмотра JSON и value-конвертеры."));

        return table;
    }

    private static XElement CreateTableRow(string col1, string col2, string col3, bool header = false)
    {
        string? shade = header ? "E2E8F0" : null;
        return new XElement(W + "tr",
            CreateSimpleCell(col1, 2500, bold: header, shadeHex: shade, fontSizeHalfPt: 22),
            CreateSimpleCell(col2, 2354, bold: header, shadeHex: shade, fontSizeHalfPt: 22),
            CreateSimpleCell(col3, 4500, bold: header, shadeHex: shade, fontSizeHalfPt: 22)
        );
    }

    private static XElement CreateSimpleCell(string text, int widthTwips, bool bold, string? shadeHex, int fontSizeHalfPt)
    {
        var tcPr = new XElement(W + "tcPr",
            new XElement(W + "tcW", new XAttribute(W + "w", widthTwips), new XAttribute(W + "type", "dxa")));
        if (!string.IsNullOrEmpty(shadeHex))
        {
            tcPr.Add(new XElement(W + "shd", new XAttribute(W + "val", "clear"), new XAttribute(W + "color", "auto"), new XAttribute(W + "fill", shadeHex)));
        }

        string[] lines = text.Split('\n');
        var cell = new XElement(W + "tc", tcPr);
        foreach (string line in lines)
        {
            cell.Add(new XElement(W + "p",
                new XElement(W + "pPr",
                    new XElement(W + "spacing", new XAttribute(W + "after", "40"), new XAttribute(W + "line", "260"), new XAttribute(W + "lineRule", "auto")),
                    new XElement(W + "jc", new XAttribute(W + "val", "left"))
                ),
                CreateRun(line, fontSizeHalfPt, bold: bold)
            ));
        }

        return cell;
    }

    private static XElement CreateImageParagraph(ScreenshotSpec spec, string filePath)
    {
        (int pxW, int pxH) = ReadPngDimensions(filePath);

        const long emuPerCm = 360000L;
        const long maxWidthEmu = (long)(16.0 * emuPerCm);
        const long maxHeightEmu = (long)(13.2 * emuPerCm);

        double ratioX = (double)maxWidthEmu / pxW;
        double ratioY = (double)maxHeightEmu / pxH;
        double scale = Math.Min(ratioX, ratioY);

        long cx = Math.Max(1, (long)Math.Round(pxW * scale));
        long cy = Math.Max(1, (long)Math.Round(pxH * scale));
        uint docId = (uint)spec.Index;

        return new XElement(W + "p",
            new XElement(W + "pPr",
                new XElement(W + "keepNext"),
                new XElement(W + "spacing", new XAttribute(W + "before", "120"), new XAttribute(W + "after", "60"), new XAttribute(W + "line", "240"), new XAttribute(W + "lineRule", "auto")),
                new XElement(W + "jc", new XAttribute(W + "val", "center"))
            ),
            new XElement(W + "r",
                new XElement(W + "drawing",
                    new XElement(Wp + "inline",
                        new XAttribute("distT", "0"),
                        new XAttribute("distB", "0"),
                        new XAttribute("distL", "0"),
                        new XAttribute("distR", "0"),
                        new XElement(Wp + "extent", new XAttribute("cx", cx), new XAttribute("cy", cy)),
                        new XElement(Wp + "docPr", new XAttribute("id", docId), new XAttribute("name", $"Picture {docId}")),
                        new XElement(Wp + "cNvGraphicFramePr",
                            new XElement(A + "graphicFrameLocks",
                                new XAttribute(XNamespace.Xmlns + "a", A),
                                new XAttribute("noChangeAspect", "1"))),
                        new XElement(A + "graphic",
                            new XAttribute(XNamespace.Xmlns + "a", A),
                            new XElement(A + "graphicData",
                                new XAttribute("uri", Pic.NamespaceName),
                                new XElement(Pic + "pic",
                                    new XAttribute(XNamespace.Xmlns + "pic", Pic),
                                    new XElement(Pic + "nvPicPr",
                                        new XElement(Pic + "cNvPr", new XAttribute("id", docId), new XAttribute("name", spec.FileName)),
                                        new XElement(Pic + "cNvPicPr")),
                                    new XElement(Pic + "blipFill",
                                        new XElement(A + "blip", new XAttribute(R + "embed", spec.RelId)),
                                        new XElement(A + "stretch", new XElement(A + "fillRect"))),
                                    new XElement(Pic + "spPr",
                                        new XElement(A + "xfrm",
                                            new XElement(A + "off", new XAttribute("x", "0"), new XAttribute("y", "0")),
                                            new XElement(A + "ext", new XAttribute("cx", cx), new XAttribute("cy", cy))),
                                        new XElement(A + "prstGeom",
                                            new XAttribute("prst", "rect"),
                                            new XElement(A + "avLst"))))))
                    )
                )
            )
        );
    }

    private static (int Width, int Height) ReadPngDimensions(string path)
    {
        byte[] header = new byte[24];
        using FileStream fs = File.OpenRead(path);
        int read = fs.Read(header, 0, 24);
        if (read < 24 || header[0] != 0x89 || header[1] != 0x50 || header[2] != 0x4E || header[3] != 0x47)
        {
            throw new InvalidOperationException($"Файл {path} не является корректным PNG.");
        }

        int width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
        int height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
        return (width, height);
    }

    private static XElement TitleParagraph(string text, int fontSizeHalfPt, bool bold, int spaceAfter)
    {
        return new XElement(W + "p",
            new XElement(W + "pPr",
                new XElement(W + "spacing", new XAttribute(W + "after", spaceAfter), new XAttribute(W + "line", "300"), new XAttribute(W + "lineRule", "auto")),
                new XElement(W + "jc", new XAttribute(W + "val", "center"))
            ),
            CreateRun(text, fontSizeHalfPt, bold: bold)
        );
    }

    private static XElement Heading1(string text, bool pageBreakBefore = false)
    {
        var pPr = new XElement(W + "pPr",
            new XElement(W + "keepNext"));
        if (pageBreakBefore)
        {
            pPr.Add(new XElement(W + "pageBreakBefore"));
        }

        pPr.Add(new XElement(W + "spacing", new XAttribute(W + "before", "200"), new XAttribute(W + "after", "160"), new XAttribute(W + "line", "360"), new XAttribute(W + "lineRule", "auto")));
        pPr.Add(new XElement(W + "jc", new XAttribute(W + "val", "left")));

        return new XElement(W + "p", pPr, CreateRun(text, 30, bold: true));
    }

    private static XElement Heading2(string text)
    {
        return new XElement(W + "p",
            new XElement(W + "pPr",
                new XElement(W + "keepNext"),
                new XElement(W + "spacing", new XAttribute(W + "before", "180"), new XAttribute(W + "after", "100"), new XAttribute(W + "line", "360"), new XAttribute(W + "lineRule", "auto")),
                new XElement(W + "ind", new XAttribute(W + "firstLine", "709")),
                new XElement(W + "jc", new XAttribute(W + "val", "left"))
            ),
            CreateRun(text, 28, bold: true)
        );
    }

    private static XElement BodyParagraph(string text)
    {
        return new XElement(W + "p",
            new XElement(W + "pPr",
                new XElement(W + "spacing", new XAttribute(W + "after", "100"), new XAttribute(W + "line", "360"), new XAttribute(W + "lineRule", "auto")),
                new XElement(W + "ind", new XAttribute(W + "firstLine", "709")),
                new XElement(W + "jc", new XAttribute(W + "val", "both"))
            ),
            CreateRun(text, 28)
        );
    }

    private static XElement BulletParagraph(string text)
    {
        return new XElement(W + "p",
            new XElement(W + "pPr",
                new XElement(W + "spacing", new XAttribute(W + "after", "60"), new XAttribute(W + "line", "360"), new XAttribute(W + "lineRule", "auto")),
                new XElement(W + "ind", new XAttribute(W + "left", "709"), new XAttribute(W + "hanging", "280")),
                new XElement(W + "jc", new XAttribute(W + "val", "both"))
            ),
            CreateRun("— " + text, 28)
        );
    }

    private static XElement CaptionParagraph(string text)
    {
        return new XElement(W + "p",
            new XElement(W + "pPr",
                new XElement(W + "spacing", new XAttribute(W + "before", "40"), new XAttribute(W + "after", "180"), new XAttribute(W + "line", "280"), new XAttribute(W + "lineRule", "auto")),
                new XElement(W + "jc", new XAttribute(W + "val", "center"))
            ),
            CreateRun(text, 24, italic: true)
        );
    }

    private static XElement EmptyParagraph(int spaceAfter)
    {
        return new XElement(W + "p",
            new XElement(W + "pPr",
                new XElement(W + "spacing", new XAttribute(W + "after", spaceAfter))
            ));
    }

    private static XElement CreateRun(string text, int fontSizeHalfPt, bool bold = false, bool italic = false)
    {
        var rPr = new XElement(W + "rPr",
            new XElement(W + "rFonts",
                new XAttribute(W + "ascii", "Times New Roman"),
                new XAttribute(W + "hAnsi", "Times New Roman"),
                new XAttribute(W + "cs", "Times New Roman")));

        if (bold)
        {
            rPr.Add(new XElement(W + "b"));
        }

        if (italic)
        {
            rPr.Add(new XElement(W + "i"));
        }

        rPr.Add(new XElement(W + "sz", new XAttribute(W + "val", fontSizeHalfPt)));
        rPr.Add(new XElement(W + "szCs", new XAttribute(W + "val", fontSizeHalfPt)));

        return new XElement(W + "r",
            rPr,
            new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text));
    }

    private sealed record ScreenshotSpec(string FileName, string RelId, int Index, string Caption);

    private sealed class ReportConfig
    {
        public string University { get; set; } = "ФГБОУ ВО «Сибирский государственный университет телекоммуникаций и информатики» (СибГУТИ)";
        public string Faculty { get; set; } = "[Факультет / Институт]";
        public string Department { get; set; } = "[Кафедра]";
        public string Discipline { get; set; } = "Программирование (ООП, C# / WPF)";
        public string WorkTitle { get; set; } = "Разработка приложения WPF «Планировщик задач» с применением принципов ООП (Вариант №2)";
        public string StudentName { get; set; } = "[Фамилия И.О.]";
        public string Group { get; set; } = "[Группа]";
        public string TeacherName { get; set; } = "[Фамилия И.О., должность / звание]";
        public string CityYear { get; set; } = "Новосибирск 2026";
        public string GitHubUrl { get; set; } = "[Ссылка на репозиторий GitHub — будет добавлена после выгрузки]";
    }
}
