# Сборка установщика

Исходник установщика находится в `installer/CrashDigest.iss`. Скрипт использует Inno Setup 6, если `ISCC.exe` доступен в PATH или в стандартной папке установки.

## Portable ZIP

```powershell
pwsh -File .\scripts\package.ps1
```

Архив появится в `release/CrashDigest-0.2.0-win-x64-portable.zip`. Он не устанавливает службы и не меняет системные настройки. Для запуска распакуйте архив и откройте `Tesselware.CrashDigest.exe`.

## Installer

```powershell
pwsh -File .\scripts\build-installer.ps1
```

Если Inno Setup отсутствует, скрипт собирает self-contained fallback installer `release/installer/CrashDigest-0.2.0-setup.exe` из `installer/CrashDigestInstaller`. Исходник Inno Setup также остаётся в `installer/CrashDigest.iss`. Установка по умолчанию использует `%ProgramFiles%\Tesselware\CrashDigest` с режимом `lowest`, поэтому elevation не требуется.

Удаление выполняется стандартным деинсталлятором Windows. Локальная история в `%LocalAppData%\Tesselware\CrashDigest` удаляется отдельно пользователем, если это требуется.

## Ограничения

- Подписывание установщика пока не подключено.
- Installer script рассчитан на Inno Setup 6 и архитектуру win-x64.
- .NET 8 Desktop Runtime нужен при framework-dependent публикации.



