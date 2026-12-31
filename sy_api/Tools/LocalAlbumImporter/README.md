# Local album folder importer

## Import an existing album folder

`import-folder` treats each immediate child directory as one album and its directly contained image files as that album's photos. It rejects nested folders, unsupported files, unsafe album names, and name collisions rather than silently skipping or merging data. Photos are ordered by filename using ordinal case-insensitive ordering, then ordinal ordering.

The tool is intentionally separate from API startup and the Telegram upload flow. The default mode is a read-only dry-run. The target SQLite database must already exist with all migrations applied, and both database and storage paths must be explicit. Keep staging databases and photos under the ignored `.local-album-import/` directory; never commit them.

```powershell
dotnet run --project sy_api/Tools/LocalAlbumImporter -- import-folder `
  --input "D:\Trampos Sy\Álbuns site" `
  --db .local-album-import/staging/sy.db `
  --storage-root .local-album-import/staging/photos `
  --dry-run
```

Only after reviewing a successful report, repeat with `--apply`. Each album is written in its own SQLite transaction. Source files are converted with the site's existing `SkiaPhotoProcessor` into JPEG display and thumbnail variants, matching the Telegram storage format. Album and upload timestamps represent import time because the folder structure does not provide verified capture dates. Re-importing identical source files is idempotent; existing albums with different or partial contents are rejected.

The required legacy `TelegramFileUniqueId` column stores namespaced `local:` identifiers for these imported files; they are not Telegram IDs. `ChatAlbums` and the Telegram upload flow are unchanged.
