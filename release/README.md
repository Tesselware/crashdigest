# Release artifacts

Релиз 0.2.0 собирается для Windows x64. Артефакт 0.2.0 является authoritative release для этой папки.

## Команды

```powershell
pwsh -File .\scripts\publish.ps1
pwsh -File .\scripts\package.ps1
pwsh -File .\scripts\build-installer.ps1
```

`publish.ps1` выполняет `dotnet publish` в Release для `win-x64` и создаёт portable ZIP. `package.ps1` добавляет README, LICENSE и PRIVACY в ZIP. `build-installer.ps1` запускает Inno Setup при наличии компилятора и собирает self-contained fallback installer при его отсутствии.

Артефакты лежат в `release/`. Папка `release/publish/` содержит распакованную публикацию для smoke-check.



