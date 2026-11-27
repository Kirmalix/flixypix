# Changelog

FlixyPix follows [semantic versioning](https://semver.org/). Before 1.0, a minor version
(0.x) may change formats and behavior; the release notes say when.

## Unreleased

- Videos can be grouped into named, expandable stacks in the media grid, with a chosen master video. Search and filters
  show only matching members; collections keep their own order. Stack commands are in the video context menu and Appearance.
- Stack expansion and collapse move the surrounding tiles smoothly. Removing media also animates the remaining tiles
  into place. Windows animation preferences are respected.
- Stack changes preserve the current viewport and unrelated selections. Grid updates retain existing tiles and thumbnails;
  row wraps use short fades instead of crossing the grid, and lightweight reflow also works without hardware acceleration.
- Closing the video player restores focus without briefly hiding and reopening the expanded inspector or its collapsed rail.
- Deleting or removing selected media selects the next tile (the previous one at the end). The inspector stays open, the
  tiles keep their columns and place, and Delete can continue from there. Deleting a medium on its own page returns to
  the view it was opened from instead of all media.
- Bookmarks in the player can be moved: "Move here" in the jump mark list (Shift+B) puts one at the playback position,
  Alt+←/→ shift it by 1 s (with Shift 5 s), as do the arrow buttons on a bookmark row, and its tick on the time line can
  be dragged (Esc puts it back). The video follows, the preview picture is made anew, and a name that is only the time
  follows the new time. The keys act on the bookmark last jumped to, set or moved, otherwise on the nearest one.
- Magnetic jump marks: clicking or dragging on the time line near a mark lands exactly on it; Alt places freely. In
  Settings › Video player: off, bookmarks only, or bookmarks and scenes (default), with a weak, medium or strong pull.
- The details panel stays folded or unfolded as you last set it. It no longer folds itself for good when a view or
  preference was saved in the moment before it appeared for a clicked tile.
- The catalog upgrades to schema 28 with a safety copy. Portable catalog exports use format 6 and include video stacks;
  imports continue to accept formats 1?5. Older app versions cannot open the upgraded catalog or import format 6.

## 0.9.0

**Upgrading from 0.8.0:** the catalog format stays the same (schema 27); no catalog conversion is needed.
Back up your catalog and media files as always. Older versions do not understand the new reverse sort choices.

- Filters live in one bar above the tiles. Each section opens below its button: stars, performers, studios, tag
  categories, dates, file quality and status. Each choice shows how many items it would leave, and empty choices
  appear pale. Duration bars show the spread of the results; click a bar to filter, or Shift-click to widen the range.
- Pin tags, performers, studios and star ratings to the filter bar with a right click, then switch them on and off
  with one click. Typing part of a tag, performer or studio in the search field offers it as a filter. When nothing
  matches, the empty view offers to remove the filter that would bring back the most items.
- The media count sits beside the title, with the filtered and total counts together. Appearance and sorting are in
  the same header; every sort field can run in either direction, named in words. In a narrow window, controls move
  into menus. Ctrl+1, Ctrl+2 and Ctrl+3 switch between tiles, list and video wall.
- Compare two images in the loupe with C: the reference stays on the left while the arrow keys leaf through candidates
  on the right, with zoom and position linked. C on two selected tiles compares those images. C, G or Esc ends the
  comparison. N shows a survey of selected images; X removes an image from the survey while keeping it in the library,
  and Enter opens it in the loupe. G returns to the survey.
- Drag a selection rectangle across tiles, with Ctrl to add to the selection. The view scrolls at its edges, and items
  beyond the loaded tiles join the selection on release. Shift+Delete deletes selected files after confirmation;
  Delete continues to remove entries from the catalog.
- Moving and copying files automatically choose a free name when the target name is taken; the preview lists these
  changes before proceeding. Quick access destinations no longer ask for an unnecessary rename template.
- The player window fits landscape and square videos, remembers its size and position, and offers 50%, 100% and 200%
  video sizes. An optional setting fits the window to portrait videos too. Dragging an edge keeps the video shape;
  hold Shift to resize freely. Opening the mark list or strips grows the window instead of shrinking the picture.
- Saving a still uses FFmpeg to extract the frame from the file, as ranges of pictures already do, keeping playback
  responsive with large and 10-bit videos. The player's screenshot is the fallback, with enough time to write a large
  PNG. A progress bar shows while a picture or range is being saved.
- Videos remembered within five seconds of their end start from the beginning. Bookmarks can be removed directly
  from the player's mark list through its menu or Delete.
- The Stash import wizard shows the existing local target of a previously imported record as selected, including
  when that target has been renamed.

## 0.8.0

**Upgrading from 0.7.0:** the catalog format stays the same (schema 27); a library opens without conversion,
and 0.7.0 can still open it. Back up your catalog and media files as always.

- Checking media folders is quick again in large libraries taken over from EazyFlixPix 4: the first check took up to
  a quarter of an hour without showing progress, because it wrote a file date into every older entry and queued
  each one for the search index again. The check now notes what it saw beside the catalog, takes seconds, and its
  progress moves while it runs. A check you start no longer waits behind one running in the background.
- The changes a media folder check found are easier to go through: filter them by kind and by media type, each
  with its count, and select or clear the ones shown. Each file says what changed, such as size and date before and
  now or where it was before, and a changed file of the same size gets a hint why its content may well be the same
  (another program writing tags, a copy restored from a backup). The report lists the changes by kind.
- A file whose date moved by whole hours at the same size no longer counts as changed: that is a clock change on
  memory cards and FAT drives, not new content.
- Changed files whose path the catalog spells differently, such as in another case after a takeover from
  EazyFlixPix 4, are taken over now; before, they were skipped without a word and listed as changed again.
- Taking over folder changes says what it did: a summary above the list counts imported, updated and reassigned
  files and shows why a file was skipped. New and changed media get their previews right away, videos first, while
  you go on working; the summary follows the progress.
- Missing files can be ticked like the other changes; "Remove from catalog" removes the ticked ones.
- Images open many times faster in the image viewer: JPEG, PNG, BMP, TIFF and still GIF images are read by the
  Windows image decoder, a 48-megapixel photo in about a quarter of a second instead of several seconds, also at
  full size. The next and the previous image are read ahead, so turning the page shows them at once. Animations,
  multi-page files, CMYK images and other formats are read as before.
- Tiles stay sharp when they lift under the pointer; the shadow no longer blurs pictures and text.
- Rate in the grid: every tile and every row of the list view shows five stars beside the file size, also for unrated
  items. A click sets whole stars, the same star again removes the rating; on a tile inside a selection of several it
  rates all of them. The pointer over any tile shows the file name with size, technical data, dates, tags and folder.
  A double click on a video unfolds the details when they are folded; on an image it opens the loupe.
- An import and a folder sync read what the files say about themselves: keywords become tags, and title, description,
  rating and date taken are taken over from images, from the Windows properties of videos and from XMP sidecars, such
  as ratings and keywords Lightroom wrote into the files. Only missing information is filled in. "Read metadata from
  files" under General, Import switches this off.
- Stills mode in the player (key E or the camera symbol) takes pictures out of a video: the arrow keys step by single
  frames, with Shift by ten and with Ctrl by a second, J, K and L play backward, stop and play forward, and the bar
  shows the time to the thousandth with the number of the frame. Enter saves the frame shown in full resolution. With
  a start and an end mark (I and O), "Save range as pictures" saves every frame, every n-th frame or one picture every
  so many seconds; the pictures are the frames the player showed.
- Pictures saved from a video go into a folder of their own per video below the screenshot folder, a range into one
  more below that, and they join the library at once as images that lead back to their moment in the video. Both can
  be switched off under Player, Screenshots.
- Camera RAW files are images now: DNG, Canon CR2 and CR3, Nikon NEF, Sony ARW, Fujifilm RAF, Olympus ORF, Panasonic
  RW2, Pentax PEF and further types. A RAW file is shown by the picture the camera put into it, which appears as fast
  as a JPEG and looks as the camera meant the shot. The RAW button in the image viewer (key D) develops the sensor
  data instead, which takes a moment and looks a little different; a RAW file without a usable preview is developed
  right away. Where the camera's preview is smaller than the sensor image, as with Olympus, Panasonic and Sony,
  zooming past the preview or choosing the original size develops the sensor data by itself and swaps the picture. Libraries from earlier versions get the RAW types into their image types once.
- The RAW switch of the image viewer stays as you leave it: while it is on, every RAW file is developed when you look
  at it; switched off, nothing is developed by itself. A RAW file developed once is found again and keeps showing its
  development.
- A shot the camera saved as RAW and JPEG is one item: it shows the JPEG and keeps the RAW file with it, and falls
  back to the RAW file when the JPEG is gone. An import joins such pairs by itself, the media folder check offers a
  RAW file that arrives later to its picture, and two selected items can be combined by hand. The details list both
  files, and the RAW file can be split off again. Tiles show a badge "RAW" or "RAW+JPG", which the badge settings of the tiles switch off,
  and the pointer over a tile names the camera.
- The import from Stash takes more along: how often a scene was played and its O counter with the times of both,
  the O counter of images, the cover of a scene as its thumbnail and the images of performers and studios. For
  entries that exist already these are fields like the others: they stay as they are until you take them, the two
  images are shown side by side, and an image that gets replaced is kept. Stash exports no resume position, so none
  is taken over. Exports of Stash 0.32 are read like those of 0.31; the production date of a scene, new there,
  becomes its release date where Stash has none.
- The loupe: a double click, Enter or the space bar on an image shows it large in place of the tiles, without a
  window of its own. The arrow keys leaf through the images of the list, a film strip shows the neighbours, and the
  details beside it follow. The keys of the tiles keep working: 0–5 rate (with Shift the next image follows), F pins
  a favorite, T starts the tag mode. A click or Z changes between the whole picture and its pixels, Ctrl with the
  mouse wheel zooms at the pointer, and dragging moves a zoomed picture. G leads back to the tile of the image looked
  at last. The stage is never empty: the thumbnail shows at once until the full picture is read, and the next images
  are read ahead in the direction you leaf. Images outside the tiles on show, such as on the start page or in image
  sets, still open in a window.
- The info line of the image viewer tells how a photo was taken: camera, lens, focal length, aperture, exposure time
  and ISO, read from the file, also from RAW files.

## 0.7.0

**Upgrading from 0.6.0:** the catalog format changes. FlixyPix asks before converting a library and
keeps a copy of the catalog beside it; 0.6.0 cannot open a converted library. Back up your media files
separately.

**A calmer start**

- A large library starts in seconds, also right after booting: the window is ready first, and folders, filters
  and tag lists follow while you can already work. Changing the area does not wait for them, and a view that takes
  a moment says that it is loading.
- Working in a large library is lighter: settings are no longer read anew all the time, a tag change no longer goes
  through all tags, and checking media folders reads only what lies in them, beside the window. A power failure can
  now cost the last changes, but the library stays intact.
- Very large libraries open and answer quickly: tests with a million media change areas in about 0.15 s. Folders,
  filters and tag lists are kept in the catalog and are there at once at the next start; after new media they follow
  while you work. New indexes serve the media types, watch later and the common filters, and the catalog format
  changes for them: the first start asks and makes a safety copy, as with every change of format.
- The window stands at once and shows its outline while the library opens, with the logo for a moment above it.
  The change to the finished window is a soft fade. Cancelling is offered when a start takes longer than usual.
- An encrypted library asks for its password first; the logo follows the answer. With a neutral title the start
  shows neither logo nor name.
- The welcome page of an empty library invites you to drop files, and during the first import the new items appear
  while they are found.
- The window takes its place before it appears instead of moving during the start, and always fits the screen.
  It may now be smaller (minimum height 560), so it fits laptops with a large display scale.
- FlixyPix is sharp on every monitor, also with different scaling, and the title bar follows the colour scheme on
  Windows 11. The package starts from precompiled code, which makes starts a little faster.

**A window that moves with you**

- Buttons, navigation entries and lists answer the pointer softly, and a pressed button gives way a little.
- Areas settle into place when you change them, the tiles of the next page come from the side you are heading to,
  and new filter results arrive softly. The side bars and details glide open and shut. Nothing waits for a motion:
  the new content shows as soon as it is ready. All of this stops when Windows turns animations off.
- The wheel glides in every page at the same pace on any screen, and dialogs and settings pages arrive softly.
- Notices rise into place and leave to the side; the arrows of folding groups turn, and a new favorite answers
  with a short pop.

**Tiles that keep their place**

- The tile size changes by whole columns: every step of the slider in the view menu, and every turn of
  Ctrl+wheel, adds or removes one column, and the slider says how many there are. Before, most of its way
  changed nothing.
- Changing the size keeps your place: the selected tile, or else the first one at the top, stays where it was,
  and zooming back returns to the same spot.
- Opening or closing a side bar keeps the columns; the tiles only grow or shrink a little.
- The view menu offers narrow, normal or wide spacing between tiles. Normal is a little tighter than before.
- The buttons on a tile under the pointer are smaller and sit on a light shade at the top instead of darkening
  the picture. Each can be switched off under Settings → General → Tiles. The quick collection button appears
  once the quick collection holds something; B fills it.

**A more consistent look**

- Questions answer with what will happen, such as "Delete" or "Discard", instead of Yes and No.
- Selected entries look the same everywhere, and corners and text sizes follow fixed steps.
- A notice now says what happened, such as which item became a favorite, and the status line no longer repeats it.
- "Undo" and other coloured text are easier to read on dark surfaces.
- With a contrast theme of Windows, FlixyPix uses its colours, and follows when the theme changes.

**Lock**

- A PIN is now also asked for at program start, before libraries can be seen; this can be switched off under
  Settings → Privacy → Lock. An encrypted library that opens directly asks only for its password. Like the lock,
  this guards the screen; only the encryption protects the files.
- While a PIN is set, the boss key also locks: nothing appears on screen, and showing FlixyPix again asks for the
  PIN. **Upgrading:** this is on by default; switch it off under Settings → Privacy → Lock.

**Fixes**

- A page of tiles counts what you see: a row at least half in view belongs to it. With large tiles there were
  far too many pages, and the next page moved on only a little.
- FlixyPix can run from a drive named U:. That drive letter was always treated as write-protected, so a
  portable copy on it refused to start and files on it were always listed as offline. **Upgrading:** U: is
  no longer protected by itself; choose folders FlixyPix must never write to under Settings → Storage →
  Protected folders. Folders holding FlixyPix's own data or a library cannot be protected.
- The dialog for assigning media paths no longer suggests example folders.
- The time line follows the pointer when dragged from anywhere on it, not only from its handle, and answers at once
  also in long videos.
- The video area stays black until the picture starts, so no second control bar shows there for a moment.
- A late answer from the video player no longer reads "Playback finished" and stops the time display while the
  video plays on. The time display keeps following, and a player silent for longer is reported as not responding.
- A larger interface size keeps the arrangement of the player. The control row stays one line with playback
  on the left and the tools on the right; what does not fit moves into a "More actions" menu. The player and
  dialogs open larger to match, as far as the screen allows, while windows already open keep their size
  unless they fall below the larger minimum size.
- Menus, tooltips, the full-screen bar, the time line preview and the play symbol follow the interface size.
  At 85 and 90 % the full-screen bar no longer runs off the screen.
- The main window folds its side bars according to the interface size, so the search and the buttons at the
  top stay in the window; colour scheme tiles and the action buttons of the detail page wrap when space is short.

**Player**

- A calmer player bar: only the time line and one row of controls remain, so the video gets the room. Play
  stands out in the middle, with the times at the ends of the time line. When the window narrows, buttons keep
  their size: the rating shrinks to one star, then tools move into the "More actions" menu, and a narrow
  window hides the jump mark list unless you open it.
  The file path moved to the tooltip of the time and into the right-click menu, and messages appear briefly
  over the video instead of in a status line.
- One range replaces the separate A–B loop and scene buttons: set a start and an end, then save it as a scene
  or loop it. **Changed:** a loop now starts with a click on "Loop" and no longer by itself after the end is
  set. The range tools stand in the jump mark list; while the list is hidden or in full screen, a small row
  appears once a range is begun, and the range shows on the time line.
- The pencil in the jump mark list appears when the pointer is over a mark, which leaves more room for names.

## 0.6.0

**Upgrading from 0.5.0:** the catalog format changes. FlixyPix asks before converting a library and
keeps a copy of the catalog beside it; 0.5.0 cannot open a converted library. Back up your media files
separately. Ctrl+1–9 no longer sets tags: pinned tags now work with 1–9 in the tag mode (T).

**A new layout**

- The left bar holds the areas and your collections, and folds to symbols. Tags and common filters open
  in a panel beside the media; every other filter is still one click away. Active filters stand as
  chips in the search field.
- Folders are an area of their own: walk through them with the tree, the path above the media or the
  subfolders. "Show in folder" in the details goes straight there.
- Normal work stays in the main window. The scene wall and media jobs are pages, and a double click
  opens a page per medium with its picture, timeline, marks, history and similar media. Enter and the
  play button on a tile still play.
- Performers and studios are galleries, most frequent first, with a page per entry; the table for
  maintaining entries is one click away.
- "Organize" is a work area: queues such as without tags and unrated are worked through one item at a
  time with visible progress, can be narrowed to videos, images or audio, and stand beside the
  maintenance tools.
- The start page leads with what is left to do, continue watching, recently added and recently tagged,
  instead of a banner and a notice at start.
- The details appear only while something is selected. A bar offers tag mode, collections and more for
  several items, and says when some are out of view.
- Interface size from 85 to 160 % (settings, Ctrl+Plus, Ctrl+Minus, Ctrl+0), a calmer look with the
  accent only on the main action and the current choice, and one type scale throughout.

**Tagging**

- Tag mode (T): tag with one hand using 1–9 and Q W E R, move on with the arrow keys.
- Suggestions say why they appear, compare against how common a tag is, send performers and studios to
  their categories and fall behind when ignored. Applied tags come first, and only their × removes them.

**New**

- Import from Stash: a wizard for scenes, images, galleries, groups, performers, studios and tag parents,
  with images inside archives, fast also for large exports.
- Organize: review inbox, selective parser apply, image sets, publication groups, tag hierarchy and a
  duplicate hub.
- Player: A–B loops, playback preferences per video, seek previews from memory and times on contact
  sheets; a compact bar with loop, bookmark and scene marking, grouped jump marks and a star rating.
- Portable storage with safe switching between portable and profile mode.
- Folder synchronization and undo of immediate edits per field.

**Better**

- Lists to work through: what an edit moves out of a queue stays visible as done until "Update list" or
  another view. "Create thumbnails for this list" handles all its videos.
- The thumbnail filter answers at once. The check behind it skips images, which need no thumbnail, and
  no longer decodes common formats, so it stays quick in large libraries; a file cut off further on
  counts as readable.
- Boss key: system-wide by default, also with Esc; the program in front still receives the key. Hidden
  windows return with a separate shortcut.
- Moving a library rewrites only media whose paths change, and libraries taken over before their location
  was recorded find their thumbnails again.

Compatibility and distribution:

- Catalog schema 26. Libraries from 0.5.0 (schema 17) convert on opening; older ones must first be opened
  with 0.5.0.
- The ZIP includes the .NET runtime, mpv, FFmpeg, ffprobe and third-party notices. There is no installer
  or code signature yet; Windows SmartScreen may ask for confirmation.
- Translations are AI-assisted and have not received native-speaker review.

## 0.5.0

First public release for Windows 10/11 (64-bit), distributed as a portable ZIP.

- Catalog videos, images and audio where they are, with tags, ratings, descriptions,
  collections, saved searches, advanced search, filename rules and duplicate detection.
- Browse media folders as separate roots in a resizable, scrollable sidebar. Collapsible
  sections, folder scope, tree expansion and display settings are remembered per library.
- Assign fixed quick tags with Ctrl+1–9 or number-pad digits; add items to the quick
  collection directly from media cards. Filter unrated media and missing or unreadable
  thumbnails, and sort by recently added items.
- Display complete thumbnails in 16:9 grid frames, with an optional remembered crop mode.
  High-resolution home artwork is generated locally only for the visible featured video.
- Play video and audio through mpv. Native video clicks and wheel input work with configured
  buttons and modifiers, including double-click full screen and partial wheel steps.
- Navigate jump marks in both directions with wraparound. Rename marks with the pencil,
  F2 or context menu. The jump mark panel remembers its visibility across restarts.
- Set volume directly by clicking the track; the volume button toggles mute and changes
  its symbol. Player settings clearly identify inactive shortcuts.
- Navigate by keyboard, including F6 region switching, focused sliders, context menus and
  selection across loaded media windows. The application menu provides offline help (F1),
  current shortcuts (Ctrl+F1), version, licenses and local diagnostics.
- View images with zoom, rotation, slideshows and ZIP/RAR image archives. Create thumbnails,
  clips, GIFs, joined videos and conversions through the FFmpeg job queue.
- Manage multiple libraries, optional catalog encryption, check/repair, scheduled backups,
  and import/export through JSON, CSV, NFO, M3U and tag packages. Damaged settings can recover
  from readable values or a last working copy.
- Import EazyFlixPix 4 catalogs into a new library without changing the original. Reading
  them requires an existing EazyFlixPix installation or Microsoft SQL Server Compact 4.0
  SP1 (x86); SQL Server Compact is not bundled. Partial or absent import areas are reported.
- Optional Adult Content Pack: 62 genres in ten languages, alias-aware search and filename
  suggestions, repeat-safe import and undo while the import dialog is open. Performer,
  studio and original genre lists are read from an installed EazyFlixPix 4, not shipped.
- Ten interface languages. Translations are AI-assisted and have not received native-speaker
  review. FlixyPix is GPL-3.0-or-later; the catalog reader is also available under MIT.

Compatibility and distribution:

- Catalog schema 17 stores thumbnail-health state. Existing catalogs receive an automatic
  migration backup; older application versions may not open an upgraded catalog. Back up
  media files separately, or explicitly include them in a complete backup.
- The ZIP includes the .NET runtime, mpv, FFmpeg, ffprobe and third-party notices. Keep the
  bundled folders beside FlixyPix.exe. There is no installer or code signature yet;
  Windows SmartScreen may ask for confirmation.
- Full behavioral parity with EazyFlixPix 4.8.4 has not been established. Online providers
  and live TV are outside FlixyPix's scope.
