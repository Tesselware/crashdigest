# Структура проекта

```text
18-crashdigest/
├─ CrashDigest.slnx
├─ README.md
├─ ROADMAP.md
├─ STRUCTURE.md
├─ docs/
│  ├─ architecture.md
│  ├─ ux-ui.md
│  └─ threat-model.md
├─ src/CrashDigest/
│  ├─ CrashDigest.csproj
│  ├─ App.xaml(.cs)
│  ├─ MainWindow.xaml(.cs)
│  ├─ Models/
│  ├─ Services/
│  ├─ Themes/
│  └─ ViewModels/
├─ tests/CrashDigest.Tests/
│  ├─ CrashDigest.Tests.csproj
│  └─ CrashDigestTests.cs
└─ .github/workflows/ci.yml
```

`WindowsEventLogScanner` и `LocalIncidentStore` изолированы интерфейсами. Это позволяет тестировать ViewModel без доступа к журналам и заменить WPF view layer после проверки UX.
