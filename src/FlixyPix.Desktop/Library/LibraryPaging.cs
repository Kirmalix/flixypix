using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace FlixyPix.Desktop;

/// <summary>Pages on top of endless scrolling: a page is what one sees (rows at least half in view × columns), so going to a page puts
/// its first medium at the top. The bar under the tiles shows where one is and jumps to any page (click the number or Ctrl+G).</summary>
public partial class MainWindow
{
 private (int Page, int Pages, int Size, int Total) _pager;
 private sealed record PageJump(int Index, BrowseRequest Request);
 private PageJump? _pageJump;

 /// <summary>Rows of a page: a row at least half in view counts, as one sees it, and there is always at least one.</summary>
 internal static int RowsPerPage(double viewport, double rowHeight) => Math.Max(1, (int)Math.Floor(viewport / Math.Max(1, rowHeight) + .5));

 /// <summary>Media per page.</summary>
 internal int PageSize
 {
  get
  {
   if (Tiles is not { } panel || panel.ViewportHeight <= 0) return Math.Max(1, _visibleLast - _visibleFirst + 1);
   var rowHeight = panel.ExtentHeight > 0 && _total > 0 ? panel.ExtentHeight / Math.Ceiling(_total / (double)panel.Columns) : 1;
   return RowsPerPage(panel.ViewportHeight, rowHeight) * panel.Columns;
  }
 }

 /// <summary>At the end of the result the last page cannot reach the top; once the last medium is in view, it is the current page.</summary>
 internal int CurrentPage => _total == 0 ? 0 : _visibleLast >= _total - 1 ? PageCount : Math.Max(0, _visibleFirst) / PageSize + 1;
 internal int PageCount => _total == 0 ? 0 : 1 + (_total - 1) / PageSize;

 internal async Task GoToPageAsync(int page)
 {
  if (_total == 0) return;
  page = Math.Clamp(page, 1, PageCount);
  var from = CurrentPage;
  var width = MediaList.ActualWidth;
  var request = _browse.CaptureRequest(SelectedMedia.Select(item => item.Id));
  var jump = new PageJump((page - 1) * PageSize, request);
  _pageJump = jump;
  _windowTarget = -1;
  Motion.StopTiles(MediaArea);
  try
  {
   if (_window is not null && (jump.Index < _windowStart || jump.Index >= _windowStart + MediaList.Items.Count))
   {
    ExpectLoading(request);
    _windowTarget = jump.Index;
    if (_windowShift.IsCompleted) _windowShift = _libraryTasks.Run(ShiftWindowAsync);
    await _windowShift;
    await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
   }
   else await ScrollToAsync(jump.Index);
   if (!ReferenceEquals(_pageJump, jump) || !_browse.IsCurrent(request)) return;
   if (page != from && width == MediaList.ActualWidth) Motion.EnterTiles(MediaArea, Math.Abs(page - from) == 1 ? Math.Sign(page - from) : 0);
   UpdatePager();
  }
  finally
  {
   if (ReferenceEquals(_pageJump, jump)) _pageJump = null;
   if (ReferenceEquals(_loadingFor, request)) EndLoading();
  }
 }

 /// <summary>Keep the page editor and arrows in place while the result and page count change.</summary>
 private void UpdatePager()
 {
  var state = (Page: CurrentPage, Pages: PageCount, Size: PageSize, Total: _total);
  PagerBar.Visibility = state.Pages > 1 && _cardContext.Display.ShowPager ? Visibility.Visible : Visibility.Collapsed;
  if (state == _pager) return;
  var numbersChanged = state.Page != _pager.Page || state.Pages != _pager.Pages;
  var editing = PageInput.IsKeyboardFocused &&
      PageInput.Text != _pager.Page.ToString(CultureInfo.CurrentCulture);
  _pager = state;
  var (page, pages, size, total) = state;
  if (pages <= 1) return;
  var first = (page - 1) * size + 1; var last = Math.Min(total, (long)page * size);
  PageLabel.Text = T("{0:N0}–{1:N0} of {2:N0}", first, last, total);
  if (!editing)
  {
   ResetPageInput();
   if (PageInput.IsKeyboardFocused) PageInput.SelectAll();
  }
  PageTotal.Text = "/ " + pages.ToString("N0", CultureInfo.CurrentCulture);
  var help = T("Page {0:N0} of {1:N0} · type a number and press Enter (Ctrl+G)", page, pages);
  PageInput.ToolTip = help;
  if (PageInputError.Visibility == Visibility.Visible) ShowPageInputError(T("Enter a page from 1 to {0:N0}.", pages));
  else AutomationProperties.SetHelpText(PageInput, help);
  var moveFocus = (PreviousPage.IsKeyboardFocused && page == 1) ||
      (NextPage.IsKeyboardFocused && page == pages) ||
      (numbersChanged && PageNumberButtons.IsKeyboardFocusWithin);
  if (moveFocus && PagerBar.IsVisible) FocusPageInput();
  PreviousPage.IsEnabled = page > 1;
  NextPage.IsEnabled = page < pages;
  if (!numbersChanged) return;
  PageNumberButtons.Children.Clear();
  foreach (var number in PageNumbers(page, pages))
  {
   if (number == 0) { PageNumberButtons.Children.Add(new TextBlock { Text = "…", Margin = new Thickness(4, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center, Foreground = Theme.Brush("Muted") }); continue; }
   if (number != page) PageNumberButtons.Children.Add(PagerButton(number));
  }
 }

 private void PagerSizeChanged(object sender, SizeChangedEventArgs e)
 {
  if (e.NewSize.Width < 680 && PageNumberButtons.IsKeyboardFocusWithin) FocusPageInput();
  PageNumberButtons.Visibility = e.NewSize.Width >= 680 ? Visibility.Visible : Visibility.Collapsed;
 }
 private async void PreviousPageClicked(object sender, RoutedEventArgs e) => await GoToPageAsync(CurrentPage - 1);
 private async void NextPageClicked(object sender, RoutedEventArgs e) => await GoToPageAsync(CurrentPage + 1);

 /// <summary>First, last and the neighbours of the current page; 0 stands for a gap.</summary>
 internal static IReadOnlyList<int> PageNumbers(int page, int pages)
 {
  var shown = new SortedSet<int> { 1, pages };
  for (var number = page - 1; number <= page + 1; number++) if (number >= 1 && number <= pages) shown.Add(number);
  var result = new List<int>();
  foreach (var number in shown)
  {
   if (result.Count > 0 && number - result[^1] == 2) result.Add(number - 1);
   else if (result.Count > 0 && number - result[^1] > 2) result.Add(0);
   result.Add(number);
  }
  return result;
 }

 private Button PagerButton(int target)
 {
  var tip = T("Page {0:N0}", target);
  var button = new Button { Content = target.ToString("N0", CultureInfo.CurrentCulture), ToolTip = tip, MinWidth = 30, Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(2, 0, 2, 0),
   Style = (Style)FindResource("IconButton"), FontSize = 12, FontFamily = FontFamily };
  AutomationProperties.SetName(button, tip);
  button.Click += async (_, _) => await GoToPageAsync(target);
  return button;
 }

 private void ResetPageInput()
 {
  PageInput.Text = CurrentPage.ToString(CultureInfo.CurrentCulture);
  ShowPageInputError(null);
 }
 private void ShowPageInputError(string? error)
 {
  PageInputError.Text = error ?? "";
  PageInputError.Visibility = error == null ? Visibility.Collapsed : Visibility.Visible;
  PageLabel.Visibility = error == null ? Visibility.Visible : Visibility.Hidden;
  if (error != null) AutomationProperties.SetHelpText(PageInput, error);
  else AutomationProperties.SetHelpText(PageInput, PageInput.ToolTip as string ?? "");
 }
 private void PageInputFocused(object sender, KeyboardFocusChangedEventArgs e) => PageInput.SelectAll();
 private void PageInputUnfocused(object sender, KeyboardFocusChangedEventArgs e) => ResetPageInput();
 private async void PageInputKeyDown(object sender, KeyEventArgs e)
 {
  if (e.Key == Key.Escape)
  {
   e.Handled = true;
   ResetPageInput();
   MediaList.Focus();
   return;
  }
  if (e.Key != Key.Enter) return;
  e.Handled = true;
  await SubmitPageInputAsync();
 }
 private async Task SubmitPageInputAsync()
 {
  var input = PageInput.Text;
  var total = PageCount;
  if (!int.TryParse(input, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var target) || target < 1 || target > total)
  {
   ShowPageInputError(T("Enter a page from 1 to {0:N0}.", total));
   PageInput.SelectAll();
   return;
  }
  ShowPageInputError(null);
  await GoToPageAsync(target);
  // Keep the user's newer typing intact when the jump has to load distant results.
  if (PageInput.IsKeyboardFocused && PageInput.Text == input)
  {
   ResetPageInput();
   PageInput.SelectAll();
  }
 }

 /// <summary>Ctrl+G: put the cursor into the page field.</summary>
 private void FocusPageInput()
 {
  if (PagerBar.Visibility != Visibility.Visible) return;
  PageInput.Focus();
  PageInput.SelectAll();
 }
}
