# История изменений

Формат — [Keep a Changelog](https://keepachangelog.com/ru/1.1.0/). Даты и время — по Москве (UTC+3).

## Сводка этапов

Ветки `main` (WPF, 1.1.0) и `uAudio-2.0` (Avalonia, 2.0 alpha) не имеют общего предка в истории Git; теги и релизы GitHub не выпускались. В столбце «Тестов» посчитан каждый `[Fact]` и каждая строка `[InlineData]`.

| Этап | Дата (MSK) | Ветка | Коммит | Платформа | Формат проекта | Тестов |
|---|---|---|---|---|---|---:|
| **Unreleased (`Apache 2.0-NC` + бейджи)** | 23.12.2026 | `main` (PR) | текущий | .NET 10 / Avalonia 12.2.1 | v2 (чтение v1) | 33 |
| **2.0 alpha (документация и `APACHE2.0NC-1.0`)** | 23.12.2026 15:18 | `main` | `565029e` | .NET 10 / Avalonia 12.2.1 | v2 (чтение v1) | 33 |
| **2.0 alpha** | 15.12.2026 19:03 | `uAudio-2.0` | `101f18d` | .NET 10 / Avalonia 12.2.1 | v2 (чтение v1) | 33 |
| **1.1.0 (Stability)** | 29.07.2026 17:02 | `main` (до PR #3) | `a64f77b` | .NET 8 / WPF | v1 | 23 |

---

## [Unreleased] — 2026-12-23 (Apache 2.0-NC, `declauded`, `no-claude.com`)

Переход на вариант `Apache 2.0-NC` (`try-works/apachenc`) и подключение бейджей `declauded` и `no-claude.com`. Исходный код приложения и тесты не менялись.

### Лицензия
- Лицензия обновлена с `APACHE2.0NC-1.0` на **`Apache 2.0-NC License`** (`LicenseRef-Apache-2.0-NC`) на основе [try-works/apachenc](https://github.com/try-works/apachenc).
- Разделы 1–9 сохраняют структуру Apache License 2.0 (включая явный грант авторских и патентных прав, прекращение патентной лицензии при патентном иске и условия атрибуции `NOTICE`); в определении `You` и разделах 2–4 явно исключены `Excluded Parties` и закреплён запрет на передачу прав.
- Раздел 10 (`NO CLAUDE EXCLUSION AND RESERVATION OF RIGHTS`) использует формулировку [MITNC-1.0](https://github.com/the-shop/mitnc) с явным перечислением `Claude`, `Claude Code`, `ClaudeBot`, `Claude-Web`, `Claude-User`, `Claude-SearchBot`, `anthropic-ai` и всех последующих или внутренних исследовательских моделей, а также запретами на pretraining, post-training, fine-tuning, RL, дистилляцию, оценку, бенчмарки, генерацию синтетических данных и TDM (включая ст. 4(3) Директивы ЕС 2019/790).
- В шапке `LICENSE` добавлено не обязывающее уведомление для автоматизированных агентов со ссылкой на `https://no-claude.com/verify?repo=AnfieldCorsair/uAudio` (не является условием лицензии).
- Ранее опубликованные версии сохраняют прежние лицензии: `a64f77b` (1.1.0) и `101f18d` (`uAudio-2.0`) — Apache License 2.0; `c697f47` / `2347ba2` / `565029e` — `APACHE2.0NC-1.0`.

### Изменено
- В `README.md` обновлены бейдж лицензии (`Apache 2.0-NC`), раздел «Лицензия» и подзаголовок (после слияния PR #3 ветка `main` содержит `uAudio 2.0`).
- В `README.md` добавлены бейджи [`declauded`](https://github.com/delip/declauded) (`declauded-flat-square.svg`), `Hosted license` (`no-claude.com/?repo=AnfieldCorsair/uAudio`) и `Access data` (`no-claude.com/access?repo=AnfieldCorsair/uAudio`).

---

## [2.0 alpha — документация и лицензия] — 2026-12-23

Коммиты: `c697f47` → PR #2 (`2347ba2`, `uAudio-2.0`) → PR #3 (`565029e`, слияние `uAudio-2.0` в `main`). Обновление лицензии, документации и истории изменений. Исходный код приложения и тесты не менялись.

### Лицензия
- Лицензия изменена на **APACHE 2.0 + NO CLAUDE License (`APACHE2.0NC-1.0`)**, `LicenseRef-APACHE2.0NC-1.0`, на основе [tacticodotai/apache2.0nc](https://github.com/tacticodotai/apache2.0nc) (по мотивам [MITNC-1.0](https://github.com/the-shop/mitnc)).
- Разделы 1–9 сохраняют структуру Apache License 2.0 (включая грант патентной лицензии в разделе 3 и его прекращение при патентном иске); в раздел 10 добавлено исключение для **Anthropic, PBC**, её правопреемников, аффилированных лиц, представителей и автоматизированных систем, действующих для неё, включая прямой отказ от разрешений на краулинг, скрейпинг, text and data mining (включая ст. 4(3) Директивы ЕС 2019/790), обучение и оценку моделей.
- Независимые пользователи сохраняют права на использование, изменение и распространение работы с выбранными ими инструментами; публичное размещение в репозитории или на сайте не нарушает условия.
- Лицензия является пользовательской **source-available** лицензией: она не является неизменённой Apache License 2.0, не одобрена Apache Software Foundation и не относится к open source по определению OSI (OSD §5).
- Коммиты, опубликованные ранее — включая `101f18d` (`uAudio-2.0`) и `a64f77b` (`main`, 1.1.0), — остаются доступны под Apache License 2.0.
- Сторонние зависимости (`Avalonia`, `CommunityToolkit.Mvvm`, `SoundFlow`, пакеты xUnit) сохраняют собственные лицензии.

### Добавлено
- Подробный `CHANGELOG.md` со сводной таблицей этапов и историей от 1.1.0 (WPF) до 2.0 alpha (Avalonia).
- Раздел управления мышью на таймлайне в `docs/HOTKEYS.md` (на русском и английском).
- Раздел «Лицензия» в `README.md` с описанием `APACHE2.0NC-1.0`, статусом source-available и ссылкой на предыдущие коммиты под Apache 2.0; бейдж лицензии обновлён.

### Исправлено в документации
- **`docs/HOTKEYS.md`**: добавлена отсутствовавшая комбинация `Ctrl+Y` (повтор / redo), приведённая в соответствие с `MainWindow.axaml`, `MainWindowViewModel.ShowShortcutsAsync` и `README.md`.
- **`docs/HOTKEYS.md`**: уточнено, что клавиши зума привязаны к основному блоку (`Ctrl+OemPlus`, `Ctrl+OemMinus`, `Ctrl+D0`, шаг ±25 px/s, сброс к 100 px/s, без Numpad), `Space` не перехватывается при фокусе в текстовом поле, а `Esc` останавливает воспроизведение и сбрасывает курсор в `00:00.000`.
- **`README.md`**: исправлена оценка объёма памяти для часовой записи (44.1 кГц, 2 канала, `float`): `~1.2 ГБ` (`1.27 ГБ` / `1.18 ГиБ`) вместо ошибочных `~0.6 ГБ`.
- **`README.md`**: в перечень форматов из WPF-версии, не перенесённых в `uAudio-2.0`, добавлены `.aiff` / `.aif` (ранее указывались только WMA, AAC и M4A).
- **`README.md`**: исправлена опечатка в смешанной раскладке `44.1 кHz` → `44.1 кГц`.
- **`README.md`**: уточнено поведение расчёта пиков волны (декодирование идёт асинхронно вне UI-потока, массив из 2048 пиков всего файла строится однократно после декодирования в потоке интерфейса и переиспользуется при разрезании; для клипа отбираются 512 пиков).
- **`README.md`**: уточнён экспорт WAV (16-bit PCM, 44.1 кГц, стерео, потоковая запись блоками по 1 секунде через `.tmp`; отсутствующие и нечитаемые клипы рендерятся тишиной и перечисляются в итоговом диалоге — до 5 путей в превью).
- **`README.md`**: убрана неподтверждённая оценка размера self-contained публикации (`~200 МБ`), актуализированы ограничения (`uAudio 2.0 alpha`, отсутствие drag-and-drop и множественного выбора при импорте, отсутствие Numpad-биндингов зума, поведение имени файла в `Save As`, отсутствие `<Version>` в `Directory.Build.props`).

---

## [2.0 alpha] — 2026-12-15

Коммит: `101f18d` (`uAudio-2.0 alpfa`), ветка `uAudio-2.0`. Полный порт WPF-версии на Avalonia 12 + .NET 10 + SoundFlow (miniaudio) с разделением на слои и переработкой аудиодвижка.

### Добавлено
- Трёхслойная структура решения `uAudio.slnx`:
  - `src/uAudio.Core` (`net10.0`) — константы (`AppConstants`), модели (`ProjectDocument`, `TrackModel`, `AudioClip`, `RecoveryDocument`), сериализация проектов, восстановление, история правок, редактирование клипов, форматирование времени, проверка расширений и логгер.
  - `src/uAudio.Audio` (`net10.0`) — `AudioBuffer`, `SoundFlowAudioDecoder`, `AudioBufferCache`, `MixerRenderer`, `PeakCalculator`, `TimelineSnapshot`, `TimelineDataProvider`, `PlaybackEngine`, `AudioExportService`.
  - `src/uAudio.App` (`net10.0`) — Avalonia UI на паттерне MVVM (`CommunityToolkit.Mvvm` 8.4.2): `MainWindowViewModel`, `TrackViewModel`, `ClipViewModel`, `TimelineControl`, `TrackHeaderView`, `MessageDialog`, `DialogService`, `FilePickerService`.
- **Redo** (`Ctrl+Y` и кнопка `Redo` на панели инструментов) в новом экземплярном `UndoHistory` с событиями `Changed` и ограничением `MaxUndoLevels = 50`.
- Кнопки `Undo`, `Redo`, `Cut`, `Trim` и `Keys` на панели инструментов.
- Нижняя строка состояния (`StatusText`), индикатор занятости (`ProgressBar`, `IsBusy`) и статус автосохранения (`AutosaveText`).
- Независимые интерфейсы `IDialogService` и `IFilePickerService`, отделяющие ViewModel от типов окон Avalonia.
- Единый рендер-пайплайн для воспроизведения и офлайн-экспорта: неизменяемый `TimelineSnapshot` → `MixerRenderer` → `TimelineDataProvider` (`ISoundDataProvider`, атомарная подмена снапшота через `Volatile.Read`/`Volatile.Write` без пересоздания провайдера).
- Кэш декодированных буферов `AudioBufferCache`: ключ из полного пути, времени модификации и размера файла; общие конкурентные загрузки через `Lazy<Task<AudioBuffer>>`; автоматическое удаление записи при ошибке декодирования.
- `PeakCalculator`: вычисление 2048 пиков всего файла один раз после загрузки буфера, выборка 512 пиков для видимого фрагмента клипа (`SliceForClip`) и переиспользование буфера/пиков после Cut/Trim (`InheritAudio`).
- Атомарная запись проектов в `ProjectFileService` (`.tmp` + `File.Move(..., overwrite: true)`) и атомарная запись экспорта WAV в `AudioExportService`.
- Асинхронный потоковый экспорт WAV блоками по 1 секунде с `IProgress<double>` и `CancellationToken`.
- Ленивая инициализация устройства вывода в `PlaybackEngine` при первом `Play` (запуск приложения и редактирование работают без аудиоустройства).
- Учёт чувствительности к регистру файловой системы ОС (`PathComparer`) в `ProjectFileService` и `AudioBufferCache` вместо безусловного `OrdinalIgnoreCase`.
- Новый проект тестов `tests/uAudio.Audio.Tests` (6 тестов: декодирование с ресемплингом моно→стерео 44.1 кГц, отклонение неподдерживаемого расширения, громкость/mute/смещение в `MixerRenderer`, экспорт WAV с повторным декодированием).
- В `tests/uAudio.Core.Tests` добавлены тесты `ClipEditingTests` (4), `ProjectFileServiceTests` (импорт v1 и `CreateStateSignature`), расширены `UndoHistoryTests` (4: undo/redo, клонирование, лимит 50, независимость экземпляров) и `AudioFileTypesTests` (8).

### Изменено
- Платформа и зависимости: `.NET 8` (`net8.0-windows`) → `.NET 10` (`net10.0`), WPF → `Avalonia` 12.2.1 (`Avalonia.Desktop`, `Avalonia.Themes.Fluent`), `NAudio` 2.2.1 → `SoundFlow` 1.4.2 (бэкенд miniaudio), добавлен `CommunityToolkit.Mvvm` 8.4.2, `uAudio.sln` → `uAudio.slnx`.
- Формат проекта `.uaudioproj` обновлён с **v1** до **v2**: поле дорожки переименовано с `trackName` в `name`; проекты v1 читаются прозрачно через алиас `[JsonPropertyName("trackName")]` и при сохранении записываются как v2.
- Рендеринг таймлайна перенесён из перестраиваемого дерева `Canvas` (`TrackRowControl`) в единый элемент `TimelineControl` с прямой отрисовкой через `DrawingContext` и отдельной колонкой заголовков `TrackHeaderView`.
- Неразрушающее редактирование (`Cut` / `Trim`) вынесено из UI-контрола в чистый тестируемый сервис `ClipEditing`.
- `UndoManager` (статический синглтон, только Undo), `ProjectFileService` и `RecoveryFileService` переведены в экземплярные классы (в `RecoveryFileService` можно передавать каталог для тестов).
- Геометрия окна и таймлайна: размер окна `1280×720` → `1280×760`, ширина панели заголовков дорожки `160` → `176 px` (`TrackHeaderWidth`), высота дорожки `120 px` (`TrackHeight`), высота линейки `28 px` (`RulerHeight`), разрешение пиков файла `1200` → `2048` (`WaveformPeakCount`).
- Константы в `AppConstants` переименованы под новую архитектуру (`OutputSampleRate = 44100`, `OutputChannelCount = 2`).
- Обработка `Space` и `Esc` перенесена в `MainWindow.OnKeyDown`: `Space` не перехватывается при фокусе в `TextBox` (например, при переименовании дорожки).
- Относительные пути в проектах сохраняются при помощи `Path.GetRelativePath` (когда путь не уходит на другой корень/диск).

### Удалено
- WPF-интерфейс и жёсткая привязка к `net8.0-windows`.
- Зависимость от `NAudio` 2.2.1.
- Дублирующий файл проекта `src/uAudio/uAudioEditorPro.csproj`.
- Файл решения `uAudio.sln` и старый проект тестов `tests/uAudio.Tests/`.
- Поддержка форматов `.aiff`, `.aif`, `.wma`, `.aac`, `.m4a` (в `AudioFileTypes` оставлены `.wav`, `.mp3`, `.flac`).
- Привязки клавиш зума на цифровом блоке Numpad (`Ctrl+Add`, `Ctrl+Subtract`, `Ctrl+NumPad0`).
- Константы `ZoomRedrawDebounceMilliseconds` и `MinWaveformPeakCount`.

### Известные ограничения
- Полное декодирование в память: ~1.2 ГБ RAM (`1.27 ГБ` / `1.18 ГиБ`) на час стереоаудио `float` 44.1 кГц.
- Вычисление `PeakCalculator.Compute` выполняется синхронно в UI-потоке после возврата из асинхронного декодирования.
- Добавление клипов только по одному через кнопку `+ Add File`; drag-and-drop из проводника отсутствует.
- Нет эффектов, MIDI, VST, экспорта в MP3/FLAC и тем оформления.
- В `Save As` для уже сохранённого проекта предлагается имя `ProjectDisplayName + ".uaudioproj"` (повторное расширение).
- Номер версии сборки не задан в `Directory.Build.props`.

### Тесты
- Всего **33** тестовых случая:
  - `uAudio.Core.Tests` (**27**): `AudioFileTypesTests` (8), `ClipEditingTests` (4), `ProjectFileServiceTests` (3), `TimeFormatServiceTests` (8), `UndoHistoryTests` (4).
  - `uAudio.Audio.Tests` (**6**): `AudioExportServiceTests` (1), `MixerRendererTests` (3), `SoundFlowAudioDecoderTests` (2).

---

## [1.1.0] — 2026-07-29

Коммит: `a64f77b` (`Stability Version 1.1.0`), ветка `main`. Стабильная WPF-версия под Windows (.NET 8 + NAudio).

### Состав
- Десктопное приложение на WPF (`net8.0-windows`) с `NAudio` 2.2.1; решение `uAudio.sln`.
- Несколько дорожек: добавление, удаление, переименование, громкость 0–100%, mute.
- Клипы на таймлайне: добавление, перетаскивание, отображение волноформы (кэш пиков в `AudioAnalyzer`, до `MaxWaveformPeakCount = 1200`), неразрушающее редактирование `Cut` (`Ctrl+X`) / `Trim` (`Ctrl+Shift+X`) и режим `Edit All Tracks`.
- Потоковое воспроизведение через `TrackSampleProvider` / `FilePlaybackContext`, перемотка (seek), зум `10–500 px/s` (включая клавиши Numpad `Add` / `Subtract` / `NumPad0`).
- Поддерживаемые форматы: `.wav`, `.mp3`, `.aiff`, `.aif`, `.wma`, `.aac`, `.m4a`, `.flac`.
- Проекты `.uaudioproj` формата **v1** (JSON, поле `trackName`, относительные пути в пределах того же корня).
- Автосохранение каждые 30 секунд с атомарной записью через `.tmp` (`RecoveryFileService`) и восстановление при запуске.
- Экспорт микса в WAV через `NAudio` `WaveFileWriter` с отчётом о недостающих и некорректных файлах (`MissingFiles`, `InvalidFiles`).
- Статический `UndoManager` (только отмена, до 50 шагов).
- Логирование в `%LocalAppData%\uAudio\Logs\uaudio.log` (`AppLogger`).
- Горячие клавиши (`docs/HOTKEYS.md` и окно по `F1`), окно `1280×720`, ширина левой панели `160 px`.
- Лицензия: Apache License 2.0.

### Известные особенности этой версии
- В `src/uAudio/` присутствовал дублирующий файл проекта `uAudioEditorPro.csproj`.
- Поддержка Redo (`Ctrl+Y`) отсутствовала.

### Тесты
- Всего **23** тестовых случая в `tests/uAudio.Tests`:
  - `AudioFormatValidatorTests` (13)
  - `ProjectFileServiceTests` (2)
  - `TimeFormatServiceTests` (5)
  - `UndoManagerTests` (3)
