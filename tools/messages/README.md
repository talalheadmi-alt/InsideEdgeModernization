# Screen messages

One file per screen (`<route>.txt`) with the messages it adds to `ErrorMessages.resx`, one per line:

```
Name|Text shown to the user|Comment (legacy message number, where it is used)
```

Run `powershell -NoProfile -ExecutionPolicy Bypass -File tools\Add-ErrorMessages.ps1` after a change. It adds missing
entries to `ErrorMessages.resx` and `ErrorMessages.Designer.cs` and updates changed texts. Do not edit those two files
by hand for these messages: the files here are the source, so parallel work on several screens merges without conflicts.
