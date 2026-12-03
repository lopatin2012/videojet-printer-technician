# vendor

Положите сюда `ZBC2.dll` — communication-компонент CLARiCOM/Videojet.

Файл не входит в репозиторий по условиям лицензии. Обычно он находится здесь:

`C:\Program Files (x86)\CLARICOM\CLARiTYConfig\ZBC2.dll`

Можно скопировать вручную или выполнить:

```powershell
.\tools\fetch-vendor.ps1
```

Без этого файла приложение работает с архивами и USB, но снятие параметров по сети недоступно.
