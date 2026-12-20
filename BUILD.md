# Сборка Nightshift

Нужны Windows x64, Granny 1.3.5 с MelonLoader 0.7.4, .NET Desktop Runtime 6 x64 и .NET SDK с поддержкой C# 12 или новее. Для проверки использовался SDK 10.0.404.

1. Запусти игру с MelonLoader хотя бы один раз, дождись главного меню и выйди. В папке игры должен появиться файл `MelonLoader\Il2CppAssemblies\Assembly-CSharp.dll`.
2. Открой PowerShell в папке с `build.ps1`. Подставь путь к папке с `Granny.exe` и выполни команду.

```powershell
.\build.ps1 -GameDir 'D:\Games\Granny'
```

3. Готовая сборка появится в `bin\Nightshift.dll`. Закрой игру и скопируй файл в `Mods`. Если уже установлена другая версия, сначала сохрани копию старой DLL за пределами `Mods`.

Если .NET установлен в другую папку, передай её через `-DotnetRoot`. Скрипт читает зависимости из локальной установки и оставляет файлы игры без изменений.

## Где что лежит

- [src/Nightshift.cs](src/Nightshift.cs) подключает мод к MelonLoader, обрабатывает смену сцен и нажатия клавиш.
- [src/Features](src/Features/) содержит игровые механики.
- [src/UI](src/UI/) отвечает за меню и отрисовку интерфейса.

Чтобы установить готовую версию со всеми файлами, скачай установочный ZIP со [страницы релизов](https://github.com/yallv/Granny-Nightshift/releases).
