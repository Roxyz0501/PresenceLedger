# Release 1.0.0.2

The registered /presenceledger handler opens the window and ignores arguments. There are no subcommands or plugin dependencies. A headless native ImGui fixture used the production command definition, common renderers and locale resources. It switched across all seven languages, checked five tabs with Commands immediately after Settings, verified three table columns and distinct rendered descriptions, and clicked the copy symbol in each language. The private clipboard received exactly /presenceledger each time. The fixture used a default font and simulated tab content outside Commands. Live game rendering and system clipboard integration remain untested.

All three common sources matched the canonical files byte for byte. Clean API 15 Release build and existing regression checks passed. All source manifest fields matched the packaged manifest, including both bilingual listing strings.

# Release 1.0.0.1 · 2026-12-12

Compared the published 1.0.0.0 source (12c426e) with the revised production routines in the same Windows x64 .NET 10 Release process. The local benchmark ran 100 warm-ups per variant, then 11 batches alternating the order of the two variants. Tiered compilation was disabled to prevent JIT transitions during sampling. Figures are medians per operation from Stopwatch and GC.GetAllocatedBytesForCurrentThread. They exclude plugin startup, game access, ImGui calls, chat payload construction and disk writes. Wall-clock timings varied with other work on the machine.

| Operation | Iterations/batch | µs before → after | Managed bytes before → after |
| --- | ---: | ---: | ---: |
| Three unchanged lists of 200 synthetic CharacterData rows | 2,000 | 44.278 → 9.819 | 28,800 → 0 |
| Same lists with 20 transitions each | 1,000 | 36.922 → 12.072 | 28,800 → 0 |
| Merge 384 notices for 128 names, suppress 32 native matches, prepare category labels | 1,000 | 37.633 → 17.563 | 36,321 → 0 |
| Revisit eight warm SQLite pages across four groups | 400 | 235.143 → 133.072 | 4,456 → 88 |
| Prepare or reuse 30 displayed names and 60 local timestamps per frame | 2,000 | 5.065 → 0.028 | 6,000 → 0 |

The roster comparison counted zero unchanged transitions and 666,000 changed transitions per variant including warm-up. Both notice paths emitted 96 grouped entries per batch iteration with identical source flags and prefix lengths. The label benchmark used key text in both variants. The name cache retains up to 600 strings plus 19,200 raw bytes and resets with the observing character. All rows still undergo status and identity checks on the 30-second schedule. FC suppression includes the 35,000 ms boundary.

Instrumented SQLite statement/row counts on 65 synthetic contacts, 12 UTF-16 characters per name. The target is zero history rows reloaded on a warm repeat or return and zero writes on reads. A cold first page, new second page and page after a write each read 31 rows in both versions. Each repeated or revisited page fell from 31 to 0 rows. Sixteen concurrent warm requests fell from 496 to 0 rows. Returned history fields totalled 1,364 → 0 logical bytes per repeat and 21,824 → 0 for concurrent reads, counting UTF-16 name bytes, one Int32 and two Int64 fields. These figures exclude SQLite metadata, object overhead and physical I/O. The revised reader uses one scalar data_version check at first access and on each cache hit, including 16 checks for the concurrent case, to observe external writers. No network traffic or write statements on reads. One change still writes the event and latest row in one transaction. The cache is limited to eight pages per open character, expires on committed changes or close, and cannot serve a failed version check.

The Release checks exercise slot reuse, sorting, uncertain states, renames, home worlds, FC chat/log duplicates, opposite directions, expiry, muting, observer reset, label language, display text, shifted pages, another SQLite connection, concurrent reads, eviction and restart. The original persistence and parsing checks also passed. Build with the API 15 development assemblies available to the test project. Template and local shared-source hashes, including the embedded common UI block, matched their starting values.

No live-client testing of chat, roster freshness, frame time, rendering or font switching was performed.

# Release 1.0.0.0

- Clean Release build against Dalamud API 15. Run `dotnet run --project tests/Checks.csproj -c Release` on Windows for the executable checks.
- A baseline and 600 unchanged samples produced zero transitions. Same-name contacts on different worlds and contacts in different groups have separate state. The production reader never treats an absent row as offline.
- In the disposable-directory test, opening an empty page and flushing with no changes created zero files. Ten clean configuration flushes and a change reverted before saving produced zero additional writes. Backup recovery, three backup generations and a three-attempt failure limit passed.
- The SQLite checks covered two observing characters, two home worlds, late and duplicate events, a UTC date boundary, closing and reopening, and 45 contacts across two UI pages. Listing reads at most 31 rows per page (30 displayed). One transaction per dirty flush. No roster network requests. The 30-second scan reads up to three cached lists of 200 entries each. These are implementation limits. In-game frame time and actual roster-update latency have not been measured.
- Local FC fallback parsing checked against Japanese, English, German and French examples. The primary event path uses game log message IDs 3085 and 3086.
- No live login/logout, chat filter, or in-game font/rendering test. Passive roster coverage depends on the client receiving current data. No guarantee of real-time events for every member.
