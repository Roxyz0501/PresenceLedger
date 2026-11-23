# Release 1.0.0.0

- Clean Release build against Dalamud API 15. Run `dotnet run --project tests/Checks.csproj -c Release` on Windows for the executable checks.
- A baseline and 600 unchanged samples produced zero transitions. Same-name contacts on different worlds and contacts in different groups have separate state. The production reader never treats an absent row as offline.
- In the disposable-directory test, opening an empty page and flushing with no changes created zero files. Ten clean configuration flushes and a change reverted before saving produced zero additional writes. Backup recovery, three backup generations and a three-attempt failure limit passed.
- The SQLite checks covered two observing characters, two home worlds, late and duplicate events, a UTC date boundary, closing and reopening, and 45 contacts across two UI pages. Listing reads at most 31 rows per page (30 displayed). One transaction per dirty flush. No roster network requests. The 30-second scan reads up to three cached lists of 200 entries each. These are implementation limits. In-game frame time and actual roster-update latency have not been measured.
- Local FC fallback parsing checked against Japanese, English, German and French examples. The primary event path uses game log message IDs 3085 and 3086.
- No live login/logout, chat filter, or in-game font/rendering test. Passive roster coverage depends on the client receiving current data. No guarantee of real-time events for every member.
