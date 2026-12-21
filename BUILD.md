# Сборка Nightshift

Для сборки нужны Windows x64, Granny 1.3.5 с MelonLoader 0.7.4, .NET Desktop Runtime 6 x64 и .NET SDK с поддержкой C# 12 или новее. Сборка проверена с SDK 10.0.404.

## Порядок сборки

1. Запустите игру с MelonLoader, дождитесь главного меню и выйдите из игры. В папке игры должен появиться файл `MelonLoader\Il2CppAssemblies\Assembly-CSharp.dll`.
2. Откройте PowerShell в папке с `build.ps1`. Укажите путь к папке с `Granny.exe` и выполните команду.

   ```powershell
   .\build.ps1 -GameDir 'D:\Games\Granny'
   ```

3. Проверьте, что в папке `bin` появился файл `Nightshift.dll`. Если скрипт не находит установленный SDK, повторите команду с параметром `-DotnetRoot` и укажите папку установки .NET.
4. После успешной сборки скопируйте `bin\Nightshift.dll` в папку `Mods` при закрытой игре. Резервную копию предыдущей версии храните за пределами `Mods`.

Скрипт использует зависимости из локальной установки и оставляет файлы игры без изменений. Для установки со всеми дополнительными файлами скачайте архив `Nightshift-1.2.0.zip` со [страницы релизов](https://github.com/yallv/Granny-Nightshift/releases).

## Структура проекта

- [src/Nightshift.cs](src/Nightshift.cs) подключает мод к MelonLoader, обрабатывает смену сцен и нажатия клавиш.
- [src/Features](src/Features/) содержит игровые механики.
- [src/UI](src/UI/) отвечает за меню и отрисовку интерфейса.
