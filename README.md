# 🎵 uAudio (Avalonia / .NET 10)

> Многодорожечный аудиоредактор: Avalonia 12 + .NET 10 + SoundFlow (miniaudio).
> Порт WPF-версии с закрытием техдолга.

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=.net)
![Avalonia 12](https://img.shields.io/badge/Avalonia-12.2-purple?style=flat-square)
![License](https://img.shields.io/badge/License-Apache%202.0-green?style=flat-square)
![Platform](https://img.shields.io/badge/Platform-Windows-blue?style=flat-square)

## Возможности

- Несколько дорожек: громкость, mute, переименование, удаление
- Клипы: добавление файлов, перетаскивание по таймлайну, волноформа (пики считаются один раз, асинхронно)
- Неразрушающее редактирование: выделение правой кнопкой → Cut (Ctrl+X) / Trim (Ctrl+Shift+X), опция Edit All Tracks
- Undo/Redo (Ctrl+Z / Ctrl+Y), до 50 шагов
- Воспроизведение через miniaudio, seek по линейке и клику на дорожку, зум 10–500 px/s
- Проекты `.uaudioproj` (формат v2, JSON; v1 от WPF-версии читается и обновляется)
- Автосейв-восстановление каждые 30 секунд
- Экспорт микса в WAV (16-bit PCM), недостающие файлы рендерятся тишиной и перечисляются в отчёте
- Горячие клавиши: [docs/HOTKEYS.md](docs/HOTKEYS.md)

Поддерживаемые форматы: **WAV, MP3, FLAC**. WMA/AAC/M4A из WPF-версии не переехали:
их декодировала Windows Media Foundation, а у miniaudio этих кодеков нет.

## Быстрый старт

Требуется .NET 10 SDK.

```bash
dotnet restore uAudio.slnx
dotnet run --project src/uAudio.App/uAudio.App.csproj
```

Сборка и тесты (тесты не требуют Windows и аудио-устройства):

```bash
dotnet build uAudio.slnx -c Release
dotnet test uAudio.slnx -c Release
```

Публикация под Windows (self-contained, ~200 МБ; ставится и запускается без .NET):

```bash
dotnet publish src/uAudio.App/uAudio.App.csproj -c Release -r win-x64 --self-contained true -o artifacts/win-x64
```

Целевая платформа — Windows. Код при этом не привязан к Windows API
(Avalonia + miniaudio кроссплатформенны), сборка и тесты проверяются и на Linux.

## Архитектура

```
src/uAudio.Core/    net10.0 — модели проекта, формат v1→v2, undo/redo, cut/trim, recovery
src/uAudio.Audio/   net10.0 — декодер SoundFlow, кэш буферов, микшер, playback, экспорт WAV
src/uAudio.App/     net10.0 — Avalonia: ViewModels (CommunityToolkit.Mvvm), TimelineControl, диалоги
tests/              xUnit: Core (27) + Audio (6: декодирование, микшер, экспорт)
```

Поток данных: файл → декодирование в память (44.1 кHz stereo float) → неизменяемый
`TimelineSnapshot` → `MixerRenderer` → `ISoundDataProvider` → SoundFlow `SoundPlayer` → устройство.
Тот же микшер рендерит офлайн-экспорт.

## Ограничения

- Файлы декодируются в память целиком: удобно для редактирования, но часовая запись —
  это ~0.6 ГБ RAM. Для длинных форматов нужен стриминговый декодер (следующий шаг).
- Нет эффектов, MP3/FLAC-экспорта и тем оформления — как и в оригинале, это roadmap,
  а не часть порта.

## Лицензия

Apache 2.0, [LICENSE](LICENSE). 
