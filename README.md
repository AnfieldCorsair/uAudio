# 🎵 uAudio (Avalonia / .NET 10)

> Многодорожечный аудиоредактор (**uAudio 2.0 alpha**): Avalonia 12 + .NET 10 + SoundFlow (miniaudio).
> Порт WPF-версии (1.1.0, коммит `a64f77b`) с переработкой архитектуры и закрытием техдолга.

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=.net)
![Avalonia 12](https://img.shields.io/badge/Avalonia-12.2-purple?style=flat-square)
[![License: Apache 2.0-NC](https://img.shields.io/badge/License-Apache_2.0--NC-red.svg?style=flat-square)](LICENSE)
[![declauded](https://raw.githubusercontent.com/delip/declauded/main/svg/declauded-flat-square.svg)](https://github.com/delip/declauded)
[![Hosted license](https://img.shields.io/badge/Hosted_license-no--claude.com-blue?style=flat-square)](https://no-claude.com/?repo=AnfieldCorsair/uAudio)
[![Access data](https://img.shields.io/badge/Access_data-registry-blue?style=flat-square)](https://no-claude.com/access?repo=AnfieldCorsair/uAudio)
![Platform](https://img.shields.io/badge/Platform-Windows-blue?style=flat-square)

## Возможности

- Несколько дорожек: добавление, удаление, переименование, громкость 0–100%, mute
- Клипы: добавление файла на дорожку кнопкой `+ Add File` (вставляется через 0,5 с после последнего клипа), перетаскивание по таймлайну, волноформа (декодирование выполняется асинхронно вне UI-потока; пики всего файла — 2048 отсчётов, для клипа отбираются 512 — считаются один раз при загрузке буфера и переиспользуются при разрезании)
- Неразрушающее редактирование: выделение правой кнопкой мыши с контекстным меню (`Cut Inside` / `Trim Outside`), команды и кнопки панели инструментов Cut (`Ctrl+X`) / Trim (`Ctrl+Shift+X`), опция `Edit All Tracks`
- Undo/Redo (`Ctrl+Z` / `Ctrl+Y`), до 50 шагов
- Воспроизведение через SoundFlow (miniaudio) с ленивой инициализацией устройства вывода при первом `Play`, перемотка (seek) по линейке и клику по пустому месту дорожки, зум `10–500 px/s` (по умолчанию `100 px/s`, шаг клавиш `±25 px/s`)
- Проекты `.uaudioproj` (формат v2, JSON, атомарная запись через `.tmp`; формат v1 от WPF-версии читается с преобразованием поля `trackName` → `name` и сохраняется как v2; пути к клипам в пределах одного корня/диска хранятся относительными)
- Автосейв-восстановление каждые 30 секунд при наличии несохранённых изменений (атомарная запись в `%LocalAppData%\uAudio\Recovery\last-recovery.uaudiorecovery`; лог приложения — `%LocalAppData%\uAudio\Logs\uaudio.log`)
- Экспорт микса в WAV (16-bit PCM, 44.1 кГц, стерео, потоковая запись блоками по 1 секунде через `.tmp` с отображением прогресса); отсутствующие или нечитаемые клипы рендерятся тишиной, а их список выводится в итоговом диалоге (до 5 путей в превью)
- Горячие клавиши и управление мышью: [docs/HOTKEYS.md](docs/HOTKEYS.md)
- История изменений: [CHANGELOG.md](CHANGELOG.md)

Поддерживаемые форматы: **WAV, MP3, FLAC**. Форматы **AIFF (`.aiff`, `.aif`), WMA, AAC и M4A** из WPF-версии (1.1.0) в ветку `uAudio-2.0` не перенесены: `AudioFileTypes` разрешает только `.wav`, `.mp3` и `.flac` для встроенного декодера SoundFlow/miniaudio.

## Быстрый старт

Требуется .NET 10 SDK.

```bash
dotnet restore uAudio.slnx
dotnet run --project src/uAudio.App/uAudio.App.csproj
```

Сборка и тесты (тесты не требуют Windows и аудиоустройства):

```bash
dotnet build uAudio.slnx -c Release
dotnet test uAudio.slnx -c Release
```

Публикация под Windows (self-contained; запускается без установленного .NET):

```bash
dotnet publish src/uAudio.App/uAudio.App.csproj -c Release -r win-x64 --self-contained true -o artifacts/win-x64
```

Целевая платформа — Windows. Код не привязан к Windows API
(Avalonia + miniaudio кроссплатформенны), сборка и тесты выполняются и на Linux.

## Архитектура

```
src/uAudio.Core/    net10.0 — константы, модели проекта, формат v1→v2, UndoHistory, ClipEditing, recovery, логгер
src/uAudio.Audio/   net10.0 — SoundFlow 1.4.2 (miniaudio): декодер, AudioBufferCache, MixerRenderer, PeakCalculator, playback, экспорт WAV
src/uAudio.App/     net10.0 — Avalonia 12.2.1: ViewModels (CommunityToolkit.Mvvm 8.4.2), TimelineControl, TrackHeaderView, диалоги
tests/              xUnit: Core (27) + Audio (6: декодирование, микшер, экспорт) — всего 33 тестовых случая
```

Поток данных: файл → асинхронное декодирование в память (44.1 кГц, stereo, float) →
`AudioBufferCache` → неизменяемый `TimelineSnapshot` → `MixerRenderer` →
`TimelineDataProvider` (`ISoundDataProvider`) → SoundFlow `SoundPlayer` → устройство.
Тот же `MixerRenderer` выполняет офлайн-экспорт в WAV.

## Ограничения

- Файлы декодируются в память целиком (`float`, 44.1 кГц, 2 канала): часовая запись
  занимает **~1.2 ГБ RAM** (`1.27 ГБ` / `1.18 ГиБ`, без учёта временных аллокаций при чтении).
  Для длинных записей нужен стриминговый декодер.
- Нет эффектов, MIDI, VST, экспорта в MP3/FLAC и тем оформления.
- Нет перетаскивания файлов (drag-and-drop) из проводника и множественного выбора файлов:
  клипы добавляются по одному кнопкой `+ Add File`.
- Горячие клавиши зума привязаны только к основному блоку клавиш
  (`Ctrl+OemPlus` / `Ctrl+OemMinus` / `Ctrl+D0`); клавиши Numpad (`Add` / `Subtract` / `NumPad0`)
  из версии 1.1.0 не перенесены.
- Вычисление пиков волны (`PeakCalculator.Compute`) выполняется после завершения асинхронного
  декодирования в потоке интерфейса.
- В диалоге `Save As` для уже сохранённого проекта в качестве имени по умолчанию подставляется
  `ProjectDisplayName + ".uaudioproj"`, что добавляет повторное расширение `.uaudioproj`.
- В `Directory.Build.props` номер версии сборки пока не задан; текущая ветка — `uAudio-2.0` (alpha).

## Лицензия

**Apache 2.0-NC License**, `LicenseRef-Apache-2.0-NC` —
условия на основе Apache License 2.0 (включая явный грант авторских и патентных прав в разделах 2–3,
прекращение патентной лицензии при патентном иске, условия атрибуции и `NOTICE`) с разделом 10
(`NO CLAUDE EXCLUSION AND RESERVATION OF RIGHTS`), который не предоставляет никаких прав
**Anthropic, PBC**, её правопреемникам, аффилированным лицам (доля голосов более 50% или прямой
контроль над управлением/политикой), сотрудникам, подрядчикам и агентам, действующим от её имени
или по её указанию, а также краулерам, пайплайнам обучения/дообучения/RL/дистилляции/оценки,
продуктам и внутренним исследовательским моделям (включая `Claude`, `Claude Code`, `ClaudeBot`,
`Claude-Web`, `Claude-User`, `Claude-SearchBot`, `anthropic-ai` и любые последующие системы).
Исключение включает прямой отказ от разрешений на краулинг, скрейпинг, text and data mining
(в том числе по ст. 4(3) Директивы ЕС 2019/790), обучение, генерацию синтетических данных и оценку моделей.

Независимые пользователи сохраняют права на использование, изменение, распространение,
сублицензирование и продажу работы на условиях Apache 2.0-NC с любыми выбранными инструментами;
публичное размещение в репозитории или на сайте нарушением не является. Любое распространение,
сублицензирование и производные работы должны сохранять раздел 10.

Это пользовательская **source-available** лицензия: она не является неизменённой Apache License 2.0,
не одобрена и не поддерживается Apache Software Foundation и не относится к лицензиям open source
по определению OSI (из-за ограничения по кругу лиц, OSD §5). Текст основан на
[try-works/apachenc](https://github.com/try-works/apachenc), исключение заимствовано из
[MITNC-1.0](https://github.com/the-shop/mitnc). Репозиторий также несёт бейдж
[`declauded`](https://github.com/delip/declauded) (как проект, чья лицензия исключает Anthropic, PBC)
и ссылается на страницу лицензии и публичный реестр агрегированной статистики обращений
[`no-claude.com`](https://no-claude.com/access?repo=AnfieldCorsair/uAudio).

Ранее опубликованные версии остаются доступны на действовавших для них условиях:
- коммиты [`a64f77b`](https://github.com/AnfieldCorsair/uAudio/commit/a64f77bee4363faabce35d9fd3ac8dec2d243b24)
  (1.1.0, WPF) и [`101f18d`](https://github.com/AnfieldCorsair/uAudio/commit/101f18d44327018a13e1d599d65814a76c075021)
  (`uAudio-2.0` alpha) — Apache License 2.0;
- коммиты [`c697f47`](https://github.com/AnfieldCorsair/uAudio/commit/c697f47438d18f36645756f6f832e17629dc05c4),
  [`2347ba2`](https://github.com/AnfieldCorsair/uAudio/commit/2347ba24232742071a660f688aec620bbc3f4d01) и
  [`565029e`](https://github.com/AnfieldCorsair/uAudio/commit/565029eee50cfade44bac4a681260fd81770ba1c) —
  `APACHE2.0NC-1.0`.

Сторонние зависимости (`Avalonia`, `CommunityToolkit.Mvvm`, `SoundFlow`, пакеты xUnit)
распространяются по собственным лицензиям.

[Текст лицензии](LICENSE) · [История изменений](CHANGELOG.md) · [Горячие клавиши](docs/HOTKEYS.md)
