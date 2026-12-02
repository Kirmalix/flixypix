using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FlixyPix.Core;

namespace FlixyPix.Desktop;

/// <summary>Moving bookmarks that sit a few seconds off: "Move here" puts one at the playback position, the nudge keys and
/// the row buttons shift it by 1 s (5 s with Shift), and its tick on the time line can be dragged. The video follows each
/// move, a generated preview picture is made anew, and a name that is only the time follows the new time. Scenes are kept
/// on the detail page and do not move here.</summary>
internal sealed partial class VideoPlayerWindow
{
 /// <summary>A move without a bookmark the user dealt with goes to the nearest one, but only this close.</summary>
 private const double NearestBookmarkReach = 120;
 /// <summary>The bookmark the user dealt with last: jumped to, set, moved. The move keys act on it.</summary>
 private Guid? touchedBookmark;

 private void TouchBookmark(JumpMark mark) { if (mark.Kind == JumpMarkKind.Bookmark) touchedBookmark = mark.SourceId; }

 /// <summary>The bookmark the move keys mean: the one dealt with last, otherwise the nearest one.</summary>
 private Bookmark? MoveTarget()
 {
  var bookmarks = repository.GetBookmarks(media.Id).Where(b => b.Kind == BookmarkKind.Bookmark).ToList();
  if (touchedBookmark is { } id && bookmarks.FirstOrDefault(b => b.Id == id) is { } touched) return touched;
  return bookmarks.Where(b => Math.Abs(b.PositionSeconds - LastPositionSeconds) <= NearestBookmarkReach).MinBy(b => Math.Abs(b.PositionSeconds - LastPositionSeconds));
 }
 private Bookmark? BookmarkOf(JumpMark mark) =>
  mark.Kind == JumpMarkKind.Bookmark ? repository.GetBookmarks(media.Id).FirstOrDefault(b => b.Id == mark.SourceId) : null;

 private async Task MoveBookmarkHereAsync(Bookmark? bookmark = null)
 {
  if ((bookmark ?? MoveTarget()) is not { } target) { Notify(T("No bookmark nearby. Click a bookmark first, then move it.")); return; }
  await MoveBookmarkAsync(target, LastPositionSeconds, follow: false);
 }
 private async Task NudgeBookmarkAsync(double seconds, Bookmark? bookmark = null)
 {
  if ((bookmark ?? MoveTarget()) is not { } target) { Notify(T("No bookmark nearby. Click a bookmark first, then move it.")); return; }
  await MoveBookmarkAsync(target, target.PositionSeconds + seconds, follow: true);
 }

 /// <summary>Saves the bookmark at <paramref name="seconds"/>; with <paramref name="follow"/> the video goes there, so the new place shows.</summary>
 private async Task MoveBookmarkAsync(Bookmark bookmark, double seconds, bool follow)
 {
  if (editingMark || closing) return;
  seconds = Math.Clamp(seconds, 0, durationSeconds is > 0 and double duration ? duration : double.MaxValue);
  touchedBookmark = bookmark.Id;
  if (Math.Abs(seconds - bookmark.PositionSeconds) >= .01)
  {
   repository.UpsertBookmark(bookmark with { PositionSeconds = seconds, Title = JumpMarks.RetimedTitle(bookmark.Title, bookmark.PositionSeconds, seconds) });
   Notify(T("Bookmark moved · {0} → {1}", Time(bookmark.PositionSeconds), Time(seconds)));
   RefreshMarks(); MarksEdited?.Invoke();
  }
  if (follow) await SeekToAsync(seconds);
  if (markRows.FirstOrDefault(r => r.Mark.Kind == JumpMarkKind.Bookmark && r.Mark.SourceId == bookmark.Id) is { } row) { markList.SelectedItem = row; markList.ScrollIntoView(row); }
  HighlightBookmark(bookmark.Id);
 }

 // ----- Dragging a tick on the time line -----

 /// <summary>A press on a bookmark tick: a click jumps there as before, a drag of a few pixels moves the bookmark.</summary>
 private sealed class TickDrag(FrameworkElement hit, JumpMark mark, double startX)
 {
  internal FrameworkElement Hit { get; } = hit;
  internal JumpMark Mark { get; } = mark;
  internal double StartX { get; } = startX;
  internal bool Moving { get; set; }
  internal double Seconds { get; set; } = mark.PositionSeconds;
 }
 private TickDrag? tickDrag;
 private const double TickDragThreshold = 4;

 private void AttachTickDrag(FrameworkElement hit, JumpMark mark)
 {
  hit.MouseLeftButtonDown += async (_, e) =>
  {
   e.Handled = true;
   if (mark.Kind != JumpMarkKind.Bookmark || closing) { TouchBookmark(mark); await Command(() => SeekToMarkAsync(mark)); return; }
   tickDrag = new TickDrag(hit, mark, e.GetPosition(markLayer).X); hit.CaptureMouse();
  };
  hit.MouseMove += (_, e) =>
  {
   if (tickDrag is not { } drag || !ReferenceEquals(drag.Hit, hit)) return;
   var x = e.GetPosition(markLayer).X;
   if (!drag.Moving && Math.Abs(x - drag.StartX) < TickDragThreshold) return;
   drag.Moving = true; hit.Cursor = Cursors.SizeWE;
   // Scene starts hold the dragged bookmark like a magnet, unless the magnet is off or Alt is held.
   var seconds = TimelineShare(x) * position.Maximum;
   if (MagnetReach() is { } reach && JumpMarks.Nearest(Marks.Where(m => m.Kind == JumpMarkKind.Scene), seconds, reach) is { } scene) seconds = scene.PositionSeconds;
   drag.Seconds = seconds;
   var place = TimelineX(seconds);
   Canvas.SetLeft(hit, place - hit.Width / 2);
   ShowSeekPreview(place, seconds);
  };
  hit.MouseLeftButtonUp += async (_, e) =>
  {
   if (tickDrag is not { } drag || !ReferenceEquals(drag.Hit, hit)) return;
   e.Handled = true; tickDrag = null; hit.ReleaseMouseCapture(); HideSeekPreview();
   if (!drag.Moving) { TouchBookmark(mark); await Command(() => SeekToMarkAsync(mark)); return; }
   if (BookmarkOf(mark) is { } bookmark) await Command(() => MoveBookmarkAsync(bookmark, drag.Seconds, follow: true)); else RenderMarkers();
  };
  // Esc, another window or anything else that takes the mouse away leaves the bookmark where it was.
  hit.LostMouseCapture += (_, _) => { if (tickDrag is { } drag && ReferenceEquals(drag.Hit, hit)) CancelTickDrag(); };
 }

 /// <summary>Ends a tick drag without moving the bookmark; true when one was running.</summary>
 private bool CancelTickDrag()
 {
  if (tickDrag is not { } drag) return false;
  tickDrag = null; drag.Hit.ReleaseMouseCapture(); HideSeekPreview(); RenderMarkers();
  return true;
 }

 /// <summary>Where a time lies on the time line, the inverse of <see cref="TimelineShare"/>.</summary>
 private double TimelineX(double seconds) =>
  TimelineThumbWidth / 2 + Math.Clamp(seconds / Math.Max(1e-9, position.Maximum), 0, 1) * (markLayer.ActualWidth - TimelineThumbWidth);

 // ----- Magnetic marks -----

 /// <summary>The snapping distance in seconds for the current width of the time line; null when the magnet is off or Alt is held.</summary>
 private double? MagnetReach()
 {
  if (playback.MagneticMarks == MarkMagnet.Off || (Keyboard.Modifiers & ModifierKeys.Alt) != 0) return null;
  var width = position.ActualWidth - TimelineThumbWidth;
  if (width <= 0 || position.Maximum <= 0) return null;
  var pixels = playback.MagnetStrength switch { MagnetStrength.Weak => 5.0, MagnetStrength.Strong => 14.0, _ => 9.0 };
  return pixels / width * position.Maximum;
 }

 /// <summary>The time a pointer place on the time line stands for; near a mark it is the mark's time.</summary>
 private double TimelineSeconds(double x)
 {
  var seconds = TimelineShare(x) * position.Maximum;
  var snapped = MagnetReach() is { } reach
   ? JumpMarks.Nearest(playback.MagneticMarks == MarkMagnet.Bookmarks ? Marks.Where(m => m.Kind == JumpMarkKind.Bookmark) : Marks, seconds, reach) : null;
  HighlightTick(snapped);
  return snapped?.PositionSeconds ?? seconds;
 }

 private readonly Dictionary<JumpMark, Border> tickBars = [];
 private JumpMark? highlightedTick;
 /// <summary>The tick the pointer snapped to grows a little, so the snap can be seen.</summary>
 private void HighlightTick(JumpMark? mark)
 {
  if (Equals(mark, highlightedTick)) return;
  if (highlightedTick is { } previous && tickBars.TryGetValue(previous, out var old)) { old.Width = 3; old.Height = 12; }
  highlightedTick = mark;
  if (mark is { } current && tickBars.TryGetValue(current, out var bar)) { bar.Width = 5; bar.Height = 16; }
 }

 // ----- Row buttons in the list -----

 /// <summary>Tooltips of the row buttons, translated by the list template through {local:T …}.</summary>
 private static readonly string[] RowButtonTips = [TKey("1 s earlier · with Shift 5 s"), TKey("1 s later · with Shift 5 s")];

 private async Task NudgeRowAsync(MarkRow row, int direction)
 {
  if (BookmarkOf(row.Mark) is not { } bookmark) return;
  var step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 5 : 1;
  await NudgeBookmarkAsync(direction * step, bookmark);
 }
}
