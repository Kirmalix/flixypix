using System.Windows;
using FlixyPix.Core;

namespace FlixyPix.Desktop;

public partial class MainWindow
{
 private readonly List<ImmediateEditUndo> _undoEdits = [];
 private ImmediateEditUndo? _immediateUndo => _undoEdits.LastOrDefault();
 private void RememberImmediateUndo(ImmediateEditUndo undo, string message)
 {
  if (undo.Rows.Count == 0) return;
  _undoEdits.Add(undo);
  if (_undoEdits.Count > 3) _undoEdits.RemoveAt(0);
  ImmediateUndoButton.IsEnabled = true; UpdateDetailsDraftState();
  // In tag mode every key press is an edit: the status line and the undo button say enough, a stack of notices would only cover the grid.
  if (_tagWork) { Status.Text = message; return; }
  ShowToast(message, action: T("Undo"), onAction: () => UndoImmediateAction(undo), seconds: 8, isUndo: true);
 }
 private void UndoImmediate(object? sender = null, RoutedEventArgs? e = null)
 {
  if (_immediateUndo is not { } undo) return;
  UndoImmediateAction(undo);
 }
 private void UndoImmediateAction(ImmediateEditUndo undo)
 {
  try
  {
   if (!_repository.UndoImmediateEdit(undo)) { Status.Text = T("Conflict"); return; }
   _undoEdits.Remove(undo);
   ImmediateUndoButton.IsEnabled = _immediateUndo != null; UpdateDetailsDraftState();
   Refresh(Selected?.Id); Status.Text = T("Undone");
  }
  catch (Exception error) when (error is System.IO.IOException or Microsoft.Data.Sqlite.SqliteException)
  { Status.Text = error.Message; }
 }
 private void ApplyImmediate(IReadOnlyCollection<Guid> ids, ImmediateEditFields fields, Func<MediaItem, MediaItem> change, string? message = null) =>
  RememberImmediateUndo(_repository.ApplyImmediateEdit(ids, fields, change), message ?? T("Saved"));
}
