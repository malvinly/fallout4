# Fallout 4 mods

Guidance for Claude Code in this repository: public mods for Fallout 4, one folder per mod. The rules below exist because each one was broken once before the first release and caught only by review.

## Layout

- `<mod_id>` is the mod's folder name: letters, digits and underscores only (the release workflow refuses anything else, and the tag, the zip and two file names in it are built from it).
- `<mod_id>\src\`: the mod's source and its `xmake.lua` (targets, version, plugin name). `<mod_id>\test\`: tests that run without the game. `<mod_id>\README.md`: the mod's page. `<mod_id>\development.md`: how the mod works, the log check, the files the zip installs and what the checks cover, linked from the README's "For developers" section. `<mod_id>\dist\`: filled by a build, laid out as in the game's `Data` folder, not committed.
- `docs\<mod_id>\nexus.bbcode`: the Nexus description. It carries the README's sections before "For developers" in BBCode, word for word but for the download step (Nexus's Files tab in place of GitHub's Releases), F4SE's address (its page on Nexus in place of its own site) and the screenshot's address, and ends there: "For developers" and "License" have no counterpart in it. The licence and the address of the source go in the author notes of the Nexus page's permissions, and for a mod that changes another's files, whose those files are. Nothing from `development.md` goes on Nexus.
- `docs\<mod_id>\images\`: the mod's screenshots, resized, as JPEG, with no metadata. A description shows one of them (Collectors Glow's shows two), after its opening paragraphs (Settler Built Settlements Preview's shows a second in its section on the detailed version): the README by its path here, the Nexus text by an `[img]` with the image's address on Nexus (`PLACEHOLDER-NEXUS-URL-OF-<file>` until it is uploaded there).
- `lib\commonlibf4`: the library, a git submodule. Never edit it. Read it.
- `reference-mods\`: unpacked copies of other authors' mods that a build reads, one folder per mod and version, not committed (`settler-built-settlements-1.2.0`, for `settler_built_settlements_preview`). A fresh clone does not have it.
- `.github\workflows\release.yml`: builds, tests, zips and releases one mod when a tag `<mod_id>-v<version>` is pushed.
- **A mod without a DLL** (a plugin, scripts and textures; `collectors_glow` is the model) has no `xmake.lua`. Its `src\` holds a `build.ps1`, a C# builder in `builder\` (Mutagen; its `builder.csproj` holds the mod's one `<Version>`), `scripts\` and `mcm\`; its `test\` is a C# program the build runs first. The build needs the game's own tools (script compiler, script sources, Archive2), so the workflow cannot build it and skips its tag (its first job says so in a notice, and nothing is built or released there): `tools\release-data-mod.ps1` builds it from the tag on a machine with the game and makes the draft release. Its zip carries the licence only, since nothing of a library is in what it installs.
- **A mod that changes another's files** (`manwell_rifle_fixes` is the model: a plugin of changed copies of a Creation's records, and meshes made from the Creation's own) is a mod without a DLL with these differences. It has no `scripts\` and no `mcm\`, so its name is the one `<Product>` in `builder.csproj`. **No file of the game or of a Creation is ever committed, and none is uploaded to GitHub:** the build makes the meshes from the builder's own copy of the Creation, the tests use made-up files, and the project's `<GitHubZip>false</GitHubZip>` makes `tools\release-data-mod.ps1` put only the source zip on the GitHub draft and leave the built zip in `build\release\`, for Nexus; the script also refuses a built zip that holds a mesh, a built zip with a plugin that names a master other than `Fallout4.esm` and the DLC, and a source zip that holds a plugin, an archive or a mesh, whatever the project says, and the mod's tests hold the project to that line. Its README sends the download to Nexus and says whose the meshes are. Every fix checks the value or file it replaces before changing it, and the builder reads the written plugin back. `tales_perk_fixes` is the smaller case: changed copies of two records of another author's mod and nothing else, no archive and no Archive2; its built zip stays off GitHub by the same `<GitHubZip>false</GitHubZip>` line, its notice names the mod's author, and no record of that mod is committed. `settler_built_settlements_preview` has two downloads, both on Nexus only by the same line: the simple one is the main file, and its `build.ps1 -Detailed` makes the optional one: 23 models under the simple ones' names, installed over them, copies of models of the game and of Settler Built Settlements, and no plugin or script. The release script leaves both zips in `build\release\` and refuses a mod with a `-Detailed` switch that lacks the line. By the owner's decision its pages name Settler Built Settlements and link it, and name none of its or the plans' authors.
- Root `README.md` (a card per mod), `LICENSE`, `THIRD-PARTY-NOTICES.md`, root `xmake.lua` (settings every mod shares, the two flags that keep folder names out of built files among them), `xmake-requires.lock` (the packages XMake downloads, pinned).
- `tools\write-plain-notices.ps1`: writes the notices as plain text for a release zip, used by the workflow.
- `tools\release-data-mod.ps1`: the release of a mod without a DLL (see above); `-DryRun -WorkingTree` tries it from the working folder without a tag and without a release.
- `tools\scan-built-files.ps1`: the search of built files for the build machine's folder and user names, used here and by the workflow.

**Adding a mod.** Copy the shape of `quest_savant\src\xmake.lua`, which the root file does not do for you:

- an `after_build` step that copies the DLL into `<mod_id>\dist\F4SE\Plugins\` (the workflow zips `dist` and fails without it);
- exactly one `set_version("...")` in the file, and no `}` between the plugin rule's `{` and its `name = "..."` (the workflow reads both with patterns; the workflow file holds them);
- the plugin rule's `options` written out, as Quest Savant's are, when the README says anything about what the DLL tells F4SE;
- a test target with `add_tests("default")` and a name no other mod uses;
- a display name (the plugin rule's `name`) of letters, digits, spaces, dots, underscores and hyphens only, which the workflow also checks;
- then a card in the root README, a `docs\<mod_id>\nexus.bbcode`, an in-game check table in `in-game-checks.md` (see "In-game checks"), and new libraries in `THIRD-PARTY-NOTICES.md`.

## Commands

If `xmake` is not found in a fresh shell, put its install folder on `PATH` first.

```powershell
xmake f -y -m releasedbg   # configure
xmake build -y             # build every mod; each DLL is copied into its mod's dist folder
xmake test                 # run every mod's tests; ends in "100% tests passed, 0 test(s) failed"
xmake run QuestSavantTest  # one test program directly; prints "<n> checks, 0 failed" (GetCompanionKillXPTest is the other)
pwsh tools\scan-built-files.ps1 -Path quest_savant\dist -Allow '<author name>'   # ends in "Nothing found."
pwsh collectors_glow\src\build.ps1 -GamePath '<game>'   # a mod without a DLL: runs its tests ("52 checks, 0 failed"), then builds its dist folder; scan that folder too
pwsh companion_recall\src\build.ps1 -GamePath '<game>'   # the same ("41 checks, 0 failed"); scan its dist folder too
pwsh manwell_rifle_fixes\src\build.ps1 -GamePath '<game>'   # the same ("66 checks, 0 failed"); needs the Manwell Rifle Set installed; scan its dist folder too
pwsh tales_perk_fixes\src\build.ps1 -GamePath '<game>'   # the same ("42 checks, 0 failed"); needs Tales from the Commonwealth installed; scan its dist folder too
pwsh settler_built_settlements_preview\src\build.ps1 -GamePath '<game>'   # the same ("68 checks, 0 failed"); needs Settler Built Settlements with all its plans (-PlansPath 'reference-mods\settler-built-settlements-1.2.0'; the release script takes the folder's full path from SBS_PATH) and all six DLC; scan its dist folder too. -Detailed fills dist-detailed\ with the optional detailed models, copies of the game's: scan it too, never commit it, never upload it to GitHub
```

Never start the game's script compiler in the game folder: it targets .NET 2.0 and only brings up Windows' prompt to install .NET Framework 3.5. `build.ps1` runs a copy under `obj\` on .NET Framework 4. A compiled script records the folder, user and computer it was compiled on; the build rewrites that header, and the scan is what shows it worked.

## This repository is public and stands alone

- Nothing in it names or describes anything outside it: no other project, no private setup, no folder of the machine it was written on, no user name, no mod list, no e-mail address.
- Commits use the author name and e-mail of the first commit (`git log --format='%an <%ae>' --reverse`). Check `git config user.email` against it before the first commit of a session.
- **A built file can leak what the source does not.** Before a DLL leaves the machine it was built on, run `tools\scan-built-files.ps1` on its `dist` folder. It searches for this machine's folders and user name, as plain text and as UTF-16, and first proves that it finds a planted text: a scan that has never found anything proves nothing. `-Allow` takes the author name from the mod's `xmake.lua`, which is meant to be in the DLL and holds the user name. The release workflow runs the same script on what it builds.
- Commit, tag or push only when asked. A pushed tag publishes a release.

## Claims: nothing is written that was not read

Every sentence in a README, the Nexus text, a code comment or a report to the user that says what the mod or the game does is a claim. Before writing one:

- **A claim about the game** (what a perk, script, record or function does) is checked against the game's own data: the record, the script source, the disassembly. Read all of a perk: its entries, their conditions and its script. A script runs on every trigger, whatever else was changed.
- **A claim about our code's failure behaviour** ("changes nothing", "writes to its log", "fails safely") is checked by reading the path that actually runs, into the library, for every library call the code makes, at the time it makes it. In CommonLibF4 an Address Library lookup does not return an error: an ID missing from the middle of the database returns the next ID's address, and an ID beyond its end, or a missing database, shows a message box and ends the game. Convenience functions hide lookups: `TESForm::GetFormByID` resolves three IDs on its first call and calls a function at one of them.
- **A claim about what F4SE or the library sends or does** is read from its source, not from a name. `kGameDataReady` sounds like "once, when ready"; F4SE sends it with `false` before every load of the game's data and with `true` after. The library's header says nothing; F4SE's `PluginAPI.h` does.
- **A claim about what a guard or a check catches** names what it does not catch. An exception guard stops a fault, not an endless loop; a read-back proves what is in a slot, not that the write call reported success.
- **A log line proves what the code beside it did,** no more. "Installed" means the places were found; "roll set to 0" means one roll was forced. Neither is proof that XP was multiplied, and the README must not call it that.
- **A claim about the future** ("survives game updates", "works with other mods") is written as what the mod is built for, with what has and has not been seen and with its limits. Never as a promise.
- **"Tested"** is written only about the source it is true of. After a change to how the mod finds or recognises anything, the earlier in-game results no longer count, and the public pages say "built for" until the whole check table has been run again on a build of that source. The DLL a release ships is a second build of the same source, made by the workflow: it gets the whole table once more before its draft is published (Release, step 3). A release that changes nothing under `src` but the version number needs only the log check on its DLL. A row the owner decides not to run is closed in the status paragraph as not seen, and the pages name it as a limit where a user could meet it.
- **A count or a "most / a few / mainly"** needs a count that was made. Otherwise leave the quantity out.
- **Seen, read or inferred:** when reporting to the user, say which of the three each statement is. "Seen" means in the running game. A wrong answer given confidently costs more than "I have not checked that".
- **A side effect of a change is part of the change.** When the mod makes something happen more often, list everything that event triggers in the game, the things it switches off included, and put it in the README.

When code changes behaviour, the same commit updates every place that states it: the header comment, the mod's README, `nexus.bbcode`, the root README's card, `development.md`, the log lines and the zip's file names it quotes, and the mod's check table in `in-game-checks.md`. Grep for the old wording.

## Code

- No fixed addresses and no raw offsets into the game's objects. Use the library's types and the Address Library; where the library has no definition, find the thing by name or by searching, and check what was found.
- **Everything found through an Address Library ID is checked by content before it is used or written to:** a name, a type record, a call target, a range inside the image (`scan.h`). Where no content check is possible (a data table), the read is guarded and what it returns has to identify itself (a form's own ID and type).
- **A hook looks nothing up.** No library call that resolves an ID, takes a lock or searches a table runs inside a hook: whatever a hook needs is read, checked, and cached before the hook can act on it. One exception is written down where it is made: a single log line, once per run, from the quest XP hook after the game's function has returned.
- **What is cached from the game's data is dropped when the data goes.** The game can load its data again while it runs, freeing every record. A cache of addresses is cleared on `kGameDataReady` with `false` and read again on `true`; a list a hook may be reading is replaced, never changed or freed.
- A hook that runs for everything of a kind (every perk entry, every condition) may only compare and pass on what is not ours. It tests "is this ours?" first and reads inside an object only after that.
- Hooks are installed all or none, after every place has been found and checked. The game's own function is stored before the hook that calls it is written, every write is read back (only what is read back counts), and a write that did not take puts the others back. "Installed" is logged only then, and nothing else of the plugin acts before it: a plugin that cannot install stays loaded, looks nothing up and does nothing.
- Every decision that can be separated from the game lives in a header without game or library includes and has tests, including the negative cases (what must stay untouched) and the checks of what was found. The test program pins its own number of checks; change that number with the tests. A test must be able to fail for the reason in its name: after writing one, break the code it covers and see that check fail. A bounds check is tested with the last case that fits and the first that does not. A negative claim in the README needs a test or an in-game check behind it.
- Names: the folder (`quest_savant`), the target and DLL (`QuestSavant`) and the plugin's display name (`Quest Savant`, also its log file) are three different strings; each mod's `xmake.lua` says which drives what. The docs quote the DLL name and the log name; check them against a real build.

## Release

1. Version in `<mod_id>\src\xmake.lua` (`set_version`), README and Nexus text in step. Once the release is published, the root README card's "Download" link names the new version.
2. `xmake build -y`, `xmake test`, `tools\scan-built-files.ps1`, and the mod's in-game checks (`in-game-checks.md`) on that build. Then the public pages may say "tested".
3. Commit; when asked, tag `<mod_id>-v<version>` and push. The workflow builds from the tag; no built file is ever committed, so a release always matches its source. The release is made as a draft, and its DLL is the workflow's own build, not the one tested locally: install the draft's zip, run the mod's whole check table on it (for a release that changes nothing under `src` but the version number, the log check alone), and only then publish the draft on GitHub. If a check fails, delete the draft and the tag.
4. Actions in the workflow are pinned by commit SHA, each read from the action's repository for its tag. The build job has no write token; only the release job has. The packages the build downloads are pinned in `xmake-requires.lock`; it changes only by a commit made on purpose (delete it and run `xmake f -c -y` to renew it, then read the diff), and the workflow fails when a build changes it.
5. The zip carries `LICENSE` and `THIRD-PARTY-NOTICES.md`. When a library is added, or the `lib\commonlibf4` submodule is moved to another commit, the same commit updates the notices (spdlog's version is set by the `add_requires` line in `lib\commonlibf4\lib\commonlib-shared\xmake.lua`), renews the lock, and reads again what each mod's README says about the library: the plugin record's options, and every library call the code makes. The release also carries a zip of the source with CommonLibF4 and commonlib-shared, so the source offer for them does not depend on their own repositories. spdlog's source is not in it: the notices point to spdlog's repository for that.

**A mod without a DLL** follows the same steps with these differences: its version is the one `<Version>` in `<mod_id>\src\builder\builder.csproj`; step 2 is its `build.ps1`, the scan and its check table; in step 3 the tag is pushed and then `tools\release-data-mod.ps1 -Tag <tag> -GamePath '<game>' -Allow '<author name>'` makes the draft from the tag (the workflow run the push starts builds nothing: its first job sees a mod without a DLL and the other two are skipped); the draft's files were built on the machine that ran the script, so its zip is installed and the whole table run on it before it is published, as for a DLL. Its zip carries the licence and no notices.

The zip's notices are `THIRD-PARTY-NOTICES.md` turned into plain text by `tools\write-plain-notices.ps1`, which stops at any Markdown mark it does not know: keep that file to headings, code marks, fenced licence texts, bare `<https://...>` addresses and the one link to `LICENSE`, or teach the script the new mark. Release 1.0.0's zip was made before this and holds the Markdown as it is; 1.0.1 is 1.0.0 with this and the version number, no other change under `src`.

## In-game checks

The game is started by the user, never from here. A behaviour counts as seen only after the user reports it. Each mod's list is run again after any change to its hooks.

The lists are in two files at the top of the repository, neither committed (`.gitignore`): `in-game-checks.md` holds only the checks that are still open, and `in-game-checks-archive.md` every mod's whole table with what has been seen and on which build. A fresh clone does not have them; ask the owner for them before saying anything about what was tested. When the user reports a pass, record it in the archive with the date and the build, and take the row out of the open list.
