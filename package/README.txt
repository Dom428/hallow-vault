HALLOW VAULT - backs up your game saves and settings, and puts any version back

HOW TO INSTALL
1. Right-click the zip > Properties > tick "Unblock" > OK
2. Right-click the zip > Extract All
3. Double-click INSTALL.bat (no admin needed)
4. Hallow Vault opens. It's in your Start menu and on your Desktop.

WHAT'S NEW IN 1.21
- A new look: neutral black or clean white and rounder corners, with a plain header. Everything is where it was.

WHAT'S NEW IN 1.20
- Search the Backup log and Check backups the same way as your games (Ctrl+F): a name, "failed",
  "damaged" or a date.
- New PC? Hallow family backup > Restore can now put your old PC's version onto this one. Vault first
  lists every file it would write and where. Close the apps it names (it never closes them for you);
  files it replaces are kept, and if it's cut off half-way it can put everything back. Hallow Keys'
  encrypted backups go into the folder Keys uses on this PC, unopened.

WHAT'S NEW IN 1.19
- Switches, tabs and option buttons work for screen readers and other accessibility tools: flipping one saves the
  setting or opens the page, just like a click.

WHAT'S NEW IN 1.18
- Find a game: a search box above the games (Ctrl+F) and filters - All, Needs a look, Not backed
  up yet, Turned off - with their counts. A failed last backup now shows on the game's card.
  Opening Vault with hundreds of games is much faster.
- Name a version in Restore ("before the final boss") and find versions by name, reason or date.
- Restore to a folder: a version's files go into a new folder you pick - your saves aren't touched.
- Keyboard shortcuts: Ctrl+B back up everything, Ctrl+N add a game, F5 look again, Ctrl+L backup
  log, Ctrl+, Settings, Esc clears the search (all listed in Settings).

WHAT'S NEW IN 1.17.3
- Questions and messages in Vault's own look instead of Windows' plain message boxes: verb buttons ("Remove game" /
  "Keep it"), red for removing or stopping, the safe choice focused, Esc cancels. Same questions, same answers.

WHAT'S NEW IN 1.17.2
- Update prompts show the full version number (e.g. v1.4.1).

WHAT'S NEW IN 1.17.1
- Cleaner wording: Hallow's own names on everyday screens; the parts that power it are listed under Settings > About.

WHAT'S NEW IN 1.17
- A cleaner, calmer look matching Hallow Hub: a slim header with one main button, a ... (More)
  menu for the rest (Hallow family backup, Check backups, the vault folder, the log), quiet
  buttons, Settings as its own page, slim scroll bars and a status bar.
- Restoring asks in Vault's own look: what is put back, from when, and that your current saves are
  backed up first.

WHAT'S NEW IN 1.16
- Hallow family backup (now in the ... menu): every Hallow app's settings, Hallow Keys' and
  Hallow Authenticator's encrypted backups (copied exactly as they are - never opened) and, if you
  like, Clips favourites. Daily and after changes, to another drive, a USB drive or your NAS,
  keeping the newest 14 versions (old ones go to the Recycle Bin).
- Restore picks a date, then the apps to put back (each app is asked to quit first). Test restore
  checks a version without restoring. If Windows' Ransomware protection blocks a destination,
  Vault says so and shows how to allow it.

WHAT'S NEW IN 1.15
- Light mode readability fixes: green and amber status text, accent buttons (white text on a darker
  fill for light accents like violet) and accent text are easier to read. Windows that are open
  switch look and accent straight away.

WHAT'S NEW IN 1.14
- Light and dark mode. Vault follows the look you pick in Hallow Toolkit (Light, Dark or Same as
  Windows) and switches straight away. Settings > Look: Follow Hallow, Light or Dark just for Vault.

WHAT'S NEW IN 1.13
- Second copy to a NAS share too (type \\NAS\share\folder in Settings). Every copy is read back and
  checked (SHA-256), it can keep its own number of versions, and Verify copies checks them all again.
- Restore > Preview: what changed since a backup, with sizes and times - and Restore file puts back
  just one file. Your saves are always backed up first.
- Finds saves in more common places (My Games, Saved Games, LocalLow) and shows which games Steam
  Cloud already syncs.

WHAT'S NEW IN 1.12
- Check backups (now in the ... menu, or Settings): every zip must open and every file must match
  its checksum - green, amber or red per game. It only reads. Weekly check in Settings (off).
- Add a game: back up a game no launcher knows - a name, its save folders and its .exe if you like.

WHAT'S NEW IN 1.11
- Knows where 19,000+ games keep their saves: Ludusavi's save database (from PCGamingWiki),
  downloaded from GitHub and checked weekly. Settings > Online save database.

WHAT'S NEW IN 1.10
- The second copy shows whether it's up to date, behind or out of reach, and catches up by itself.
- Spots sync conflict copies your cloud app made in the second copy.

WHAT'S NEW IN 1.9
- Settings: also back up every few hours, compression, and the Backup log.
- Right-click a game > Files to back up: include or leave out files (like *.sav or Screenshots\*).

WHAT'S NEW IN 1.8
- Updates itself from GitHub - it asks first (Settings > Check for updates).
- Games that keep settings in the registry (many Unity games) are backed up too, and more save
  folders are found for games Vault didn't know.

WHAT'S NEW IN 1.7
- Pin a version (Restore > pin) so it's never pruned.
- Save alarm: saves that suddenly shrink or vanish aren't backed up over - restore the last good one.
- New PC: Settings > Export, then Import on the new PC puts every game's newest saves back.

WHAT'S NEW IN 1.6
- Uses the Hallow accent colour you pick in Hallow Toolkit (Settings to turn it off).
- If Vault ever closes unexpectedly it keeps a crash report on this PC and tells you next time.

WHAT'S NEW IN 1.5
- One Hallow icon: with Hallow Hub running, Vault lives in Hub's tray menu (Back up everything,
  Restore, Open the vault folder) instead of its own icon. Settings > Use the Hallow icon.

WHAT'S NEW IN 1.4
- Hallow Hub's game pages show each game's Saves: last backup, Back up now, Restore.
- Hallow Remote: Back up now from your phone.

WHAT'S NEW IN 1.3
- Second copy (Settings): every backup is copied to a OneDrive, Google Drive or Dropbox folder, or a
  USB drive, and old ones are removed in step.
- Size limits per game and for the whole vault - the oldest versions go first, never a game's newest.

WHAT'S NEW IN 1.2
- Restore > Compare: see which files were added, removed, got bigger or smaller before you restore.
- Backs up a Steam game right before it updates (Settings), and never while a game is still writing
  its saves (it waits until they've been quiet for 10 seconds).

WHAT'S NEW IN 1.1
- Fixed: Hallow Vault could close itself when it saved its settings (after a backup).
- Delta Force's settings and saves are found and backed up now.
- Hallow Hub and Hallow Remote can see your backups and start one (Hallow family link).
  For scripts and Stream Deck: HallowVault.exe --cmd "backup all" (or "backup Deadlock").

WHAT IT DOES
- Finds where your games keep saves and settings: Steam's own folders, Unity and Unreal
  games' save folders, and a few well-known places. Add any other folder yourself.
- Also backs up the Hallow apps' settings (Hallow Mixer, its EQ, Hallow Hub).
- Backs up a game when it closes (only if something changed), and everything once a day.
- Keeps the last 10 backups of each game (5 to 50 in Settings).
- Restore: pick any version and it's put back. Your current saves are backed up first.
  Compare shows which files were added, removed, got bigger or smaller first.
- Backups are ordinary .zip files. By default they go to a second drive if you have one -
  a network folder (like your server) is even safer: Settings > Change.
- Second copy (Settings): every backup is copied to a OneDrive / Google Drive / Dropbox folder or a
  USB drive too. Size limits per game and for the whole vault (oldest versions go first).
- Logs, caches, crash dumps and secrets (like app keys) are left out.
- Works with Hallow Hub (each game's Saves on its page) and Hallow Remote (Back up now from your phone).
- With Hallow Hub running, Vault lives in Hub's tray icon instead of its own (Settings > Use the Hallow icon).
- Uses the Hallow accent colour picked in Hallow Toolkit. Crash reports stay on this PC (never sent).
- Light or dark: follows Hallow Toolkit (Light / Dark / Same as Windows), or pick one in Settings > Look.
- Pin a version so it's never pruned. Saves that suddenly shrink or vanish aren't backed up over.
- New PC: Settings > Export on the old one, Import on the new one.
- Games that keep settings in the registry (many Unity games) are backed up too.
- Updates itself from GitHub - it asks first (Settings > Check for updates).
- Settings: back up every few hours, compression, and the Backup log. Right-click a game to pick
  which files to back up.
- The second copy shows whether it's up to date or behind, and catches up by itself.
- Knows where 19,000+ games keep their saves (online save database, Settings; checked weekly).
- Check backups: every zip must open and every file must match its checksum - green, amber or red.
  Only reads, never changes or deletes a backup. Weekly check in Settings (off by default).
- Add a game: back up a game no launcher knows (name, save folders, optional .exe).
- Second copy on a NAS share or any folder, checked by SHA-256, with its own number of versions.
- Restore > Preview shows what changed (sizes and times); Restore file puts back just one file.
- Shows which games Steam Cloud already syncs.

UNINSTALL
Windows Settings > Apps > Hallow Vault > Uninstall. Your backups are never deleted.

CREDITS
Save database: Ludusavi manifest by Matthew T. Kennerly (MIT, https://github.com/mtkennerly/ludusavi-manifest),
compiled from PCGamingWiki (CC BY-NC-SA 3.0, https://www.pcgamingwiki.com).
Icons: Font Awesome Free 7.3.1 by Fonticons, Inc. (https://fontawesome.com), licensed CC BY 4.0 - see FontAwesome-LICENSE.txt.
