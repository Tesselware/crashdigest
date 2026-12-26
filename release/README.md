# Release artifacts

Релиз 0.1.0 собирается для Windows x64.

## Команды

```powershell
pwsh -File .\scripts\publish.ps1
pwsh -File .\scripts\package.ps1
pwsh -File .\scripts\build-installer.ps1
```

`publish.ps1` выполняет `dotnet publish` в Release для `win-x64` и создаёт portable ZIP. `package.ps1` добавляет README, LICENSE и PRIVACY в ZIP. `build-installer.ps1` запускает Inno Setup при наличии компилятора.

Артефакты лежат в `release/`. Папка `release/publish/` содержит распакованную публикацию для smoke-check.
