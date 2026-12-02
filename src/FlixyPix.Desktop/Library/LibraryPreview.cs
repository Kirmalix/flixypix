using System.IO;
using System.Windows;
using FlixyPix.Core;

namespace FlixyPix.Desktop;

public partial class MainWindow
{
 private int _inspectorFileRevision;
 private Guid? _inspectorFileItemId;

 private void SetInspectorOpenAction(bool enabled, bool needsRelink)
 {
  var transferFocus = needsRelink ? InspectorOpen.IsKeyboardFocused : InspectorRelink.IsKeyboardFocused;
  InspectorOpen.IsEnabled = enabled;
  InspectorRelink.Visibility = needsRelink ? Visibility.Visible : Visibility.Collapsed;
  InspectorOpen.Visibility = needsRelink ? Visibility.Collapsed : Visibility.Visible;
  if (transferFocus && enabled) (needsRelink ? InspectorRelink : InspectorOpen).Focus();
 }
 private void InspectorRelinkClicked(object sender, RoutedEventArgs e) => RelinkFile();

 private async Task CheckInspectorFileAsync(MediaItem item, int revision, CancellationToken token)
 {
  var preferBest = _repository.GetPreferences().Playback.PlayBestVersion;
  var available = await Task.Run(() => CanOpenFromInspector(item, preferBest), token);
  if (token.IsCancellationRequested || _closing || _inspectorFileRevision != revision || Selected?.Id != item.Id || SelectedMedia.Count != 1) return;
  if (!available) MetadataLabel.Text += T("\nFile is currently unavailable");
  SetInspectorOpenAction(enabled: true, needsRelink: !available);
 }

 private async Task LoadSelectedPreviewAsync(MediaItem? item)
 {
  var version = ++_previewVersion; Preview.Source = null;
  var source = item?.ThumbnailPath ?? (item?.Kind == MediaKind.Image ? item.Path : null);
  if (string.IsNullOrEmpty(source) || !File.Exists(source)) return;
  try
  {
   var bitmap = await DesktopImaging.LoadBitmapAsync(source,800);
   if (version == _previewVersion && !_closing) Preview.Source = bitmap;
  }
  catch (Exception error) when (error is IOException or InvalidDataException or InvalidOperationException or ArgumentException or UnauthorizedAccessException)
  { if (version == _previewVersion && !_closing) Status.Text = T("Preview not available: ") + error.Message; }
 }
}
