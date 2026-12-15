using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Memory.App.Services;
using Memory.App.ViewModels;
using Memory.Core.Abstractions;
using Memory.Core.Models;
using Memory.Core.Services;

namespace Memory.App;

public partial class MainWindow : Window
{
    private readonly IAnniversaryRepository _repository;
    private readonly SettingsStore _settingsStore;
    private readonly DateOnly _today;

    private CalendarViewModel _calendar;
    private Anniversary? _editing;
    private AppSettings _settings;
    private int _year;
    private int _month;
    private bool _allowClose;
    private bool _quickOpen;
    private Anniversary? _deleted;
    private DispatcherTimer? _undoTimer;

    // 注册表里当前实际的开机自启状态，用来判断有没有变
    private bool _appliedAutoStart;

    // 加载控件值时会触发 ValueChanged，这期间不要写回设置
    private bool _loadingSettings = true;

    public MainWindow(IAnniversaryRepository repository, SettingsStore settingsStore, AppSettings settings)
    {
        _repository = repository;
        _settingsStore = settingsStore;
        _settings = settings;
        _today = DateOnly.FromDateTime(DateTime.Today);
        _year = _today.Year;
        _month = _today.Month;

        InitializeComponent();

#if DEBUG
        // 开发时在标题里显示构建时间，方便确认跑的是哪一版；
        // 发布版是单文件，Assembly.Location 为空，不能用它取时间
        var exePath = Environment.ProcessPath;
        if (exePath is not null)
        {
            Title = $"记忆  ·  构建 {File.GetLastWriteTime(exePath):HH:mm:ss}";
        }
#endif

        _calendar = BuildCalendar(null);
        DataContext = _calendar;
        UpdateYearChrome();
        UpdateUpcoming();
        UpdateMonthView();
        UpdateRecordList();
        LoadSettingsIntoControls();

        var version = typeof(MainWindow).Assembly.GetName().Version;
        if (version is not null)
        {
            VersionLabel.Text = $"v{version.Major}.{version.Minor}.{version.Build}";
        }
        _appliedAutoStart = _settings.AutoStart;

        DayView.ItemActivated += OnDayActivated;
        WeekView.ItemActivated += OnDayActivated;



        MonthView.DayActivated += (_, date) => JumpTo(date);
        MonthView.MonthShiftRequested += (_, delta) => ShiftMonth(delta);
        RecordView.DayActivated += (_, date) => JumpTo(date);
        Loaded += (_, _) => MoveTo(_today);
    }

    public event EventHandler? HiddenToTray;

    // ===== 日历 =====

    private CalendarViewModel BuildCalendar(string? category)
        => new(_repository.GetAll(), _year, _today, category);

    private string? CurrentCategory()
        => CategoryList?.SelectedItem is ListBoxItem { Content: string text } && text != "全部"
            ? text
            : null;

    private void Reload(DateOnly? anchor = null)
    {
        var visibleTop = WeekModeButton?.IsChecked == true ? WeekView.TopDate() : DayView.TopDate();
        var target = anchor ?? visibleTop ?? new DateOnly(_year, 1, 1);

        _year = Math.Clamp(target.Year, CalendarViewModel.MinYear, CalendarViewModel.MaxYear);
        _calendar = BuildCalendar(CurrentCategory());
        DataContext = _calendar;
        UpdateYearChrome();
        UpdateUpcoming();
        UpdateMonthView();
        UpdateRecordList();

        MoveTo(target);
    }

    // ===== 即将到来 / 搜索 =====

    private void UpdateUpcoming()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var entries = UpcomingCalculator
            .Take(_repository.GetAll(), today, 3)
            .Select(item => new UpcomingEntry(item))
            .ToList();

        UpcomingList.ItemsSource = entries;
        UpcomingEmpty.Visibility = entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnUpcomingClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: DateOnly date })
        {
            JumpTo(date);
        }
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        var keyword = SearchBox.Text.Trim();
        var searching = keyword.Length > 0;

        CategoryList.Visibility = searching ? Visibility.Collapsed : Visibility.Visible;
        SearchResults.Visibility = searching ? Visibility.Visible : Visibility.Collapsed;

        if (!searching)
        {
            SearchResults.ItemsSource = null;
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);

        SearchResults.ItemsSource = _repository.GetAll()
            .Where(item =>
                item.Title.Contains(keyword, StringComparison.CurrentCultureIgnoreCase) ||
                item.Note.Contains(keyword, StringComparison.CurrentCultureIgnoreCase) ||
                PinyinInitials.Of(item.Title).Contains(keyword, StringComparison.OrdinalIgnoreCase))
            .Select(item =>
            {
                var date = AnniversaryCalculator.NextOccurrence(item, today);
                return new UpcomingEntry(item.Title, date, date.DayNumber - today.DayNumber);
            })
            .OrderByDescending(entry => entry.Days >= 0)
            .ThenBy(entry => entry.Date)
            .Take(30)
            .ToList();
    }

    private void OnSearchResultSelected(object sender, SelectionChangedEventArgs e)
    {
        if (SearchResults.SelectedItem is not UpcomingEntry entry)
        {
            return;
        }

        SearchBox.Text = string.Empty;
        JumpTo(entry.Date);
    }

    /// <summary>跳到某一天并打开当天信息。</summary>
    private void JumpTo(DateOnly date)
    {
        MoveTo(date);

        var row = _calendar.Days.FirstOrDefault(day => day.Date == date);

        if (row is not null)
        {
            OpenInfo(row);
        }
    }

    private void OnCategoryChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        Reload();
    }

    private void OnDayActivated(object? sender, DayRow row) => OpenInfo(row);

    // ===== 当天信息 =====

    private DateOnly _infoDate;

    private void OpenInfo(DayRow row)
    {
        _infoDate = row.Date;

        InfoDate.Text = $"{row.Date.Year} 年 {row.Date.Month} 月 {row.Date.Day} 日";
        InfoWeekday.Text = WeekdayText.Of(row.Date);

        InfoList.ItemsSource = row.Items;
        InfoList.Visibility = row.Items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        InfoEmpty.Visibility = row.Items.Count > 0 ? Visibility.Collapsed : Visibility.Visible;

        InfoLayer.Visibility = Visibility.Visible;
    }

    private void OnInfoClose(object sender, RoutedEventArgs e)
        => InfoLayer.Visibility = Visibility.Collapsed;

    private void OnInfoBackdrop(object sender, MouseButtonEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, InfoLayer))
        {
            InfoLayer.Visibility = Visibility.Collapsed;
        }
    }

    private void OnInfoAdd(object sender, RoutedEventArgs e)
    {
        InfoLayer.Visibility = Visibility.Collapsed;
        OpenEditor(null, _infoDate);
    }

    private void OnInfoEdit(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: Anniversary item })
        {
            InfoLayer.Visibility = Visibility.Collapsed;
            OpenEditor(item);
        }
    }

    private void OnInfoDelete(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: Anniversary item })
        {
            DeleteWithUndo(item);
        }
    }

    // ===== 年份与视图切换 =====

    private void OnPrevYear(object sender, RoutedEventArgs e) => ShiftYear(-1);

    private void OnNextYear(object sender, RoutedEventArgs e) => ShiftYear(1);

    // ===== 年份直跳 =====

    private void OnYearLabelClick(object sender, MouseButtonEventArgs e)
    {
        YearEdit.Text = _year.ToString();
        YearLabel.Visibility = Visibility.Collapsed;
        YearEdit.Visibility = Visibility.Visible;
        YearEdit.Focus();
        YearEdit.SelectAll();
    }

    private void OnYearEditKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            CommitYearEdit();
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            CancelYearEdit();
        }
    }

    private void OnYearEditCommit(object sender, RoutedEventArgs e) => CommitYearEdit();

    private void CommitYearEdit()
    {
        if (YearEdit.Visibility != Visibility.Visible)
        {
            return;
        }

        if (int.TryParse(YearEdit.Text.Trim(), out var year))
        {
            year = Math.Clamp(year, CalendarViewModel.MinYear, CalendarViewModel.MaxYear);

            if (year != _year)
            {
                Reload(new DateOnly(year, 1, 1));
            }
        }

        CancelYearEdit();
    }

    private void CancelYearEdit()
    {
        YearEdit.Visibility = Visibility.Collapsed;
        YearLabel.Visibility = Visibility.Visible;
    }

    private void ShiftYear(int delta)
    {
        var target = Math.Clamp(_year + delta, CalendarViewModel.MinYear, CalendarViewModel.MaxYear);

        if (target == _year)
        {
            return;
        }

        _year = target;
        _calendar = BuildCalendar(CurrentCategory());
        DataContext = _calendar;
        UpdateYearChrome();

        // 回到今年就落在今天，其他年份从 1 月 1 日开始
        MoveTo(target == _today.Year ? _today : new DateOnly(target, 1, 1));
    }

    private void OnGoToday(object sender, RoutedEventArgs e)
    {
        if (_year != _today.Year)
        {
            _year = _today.Year;
            _calendar = BuildCalendar(CurrentCategory());
            DataContext = _calendar;
            UpdateYearChrome();
        }

        _month = _today.Month;
        UpdateMonthView();
        UpdateRecordList();
        MoveTo(_today);
    }

    private void UpdateYearChrome()
    {
        if (YearLabel is null)
        {
            return;
        }

        YearLabel.Text = _year.ToString();
        PrevYearButton.IsEnabled = _year > CalendarViewModel.MinYear;
        NextYearButton.IsEnabled = _year < CalendarViewModel.MaxYear;
    }

    private void OnViewModeChanged(object sender, RoutedEventArgs e) => ApplyViewMode();

    private void ApplyViewMode()
    {
        if (DayView is null || WeekView is null || MonthView is null)
        {
            return;
        }

        var monthMode = MonthModeButton?.IsChecked == true;
        var weekMode = WeekModeButton?.IsChecked == true;
        var listMode = RecordModeButton?.IsChecked == true;
        var calendarHidden = monthMode || weekMode || listMode;

        DayView.Visibility = calendarHidden ? Visibility.Collapsed : Visibility.Visible;
        WeekView.Visibility = weekMode ? Visibility.Visible : Visibility.Collapsed;
        MonthView.Visibility = monthMode ? Visibility.Visible : Visibility.Collapsed;
        RecordView.Visibility = listMode ? Visibility.Visible : Visibility.Collapsed;

        if (listMode)
        {
            UpdateRecordList();
            return;
        }

        if (monthMode)
        {
            // 以当前看到的日期为准切到对应月份
            var anchorDate = DayView.TopDate() ?? WeekView.TopDate() ?? new DateOnly(_year, _month, 1);
            _month = anchorDate.Month;
            UpdateMonthView();
            return;
        }

        // 记住当前看到的是哪一天，切换粒度后回到同一段日期
        var anchor = weekMode ? DayView.TopDate() : WeekView.TopDate();
        MoveTo(anchor ?? new DateOnly(_year, 1, 1));
    }

    private void UpdateRecordList()
    {
        if (RecordView is null)
        {
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var entries = new List<RecordEntry>();

        foreach (var item in _repository.GetAll())
        {
            var date = AnniversaryCalculator.NextOccurrence(item, today);
            var days = date.DayNumber - today.DayNumber;

            var ordinal = AnniversaryCalculator.Ordinal(item, date) is int n and > 0
                ? (item.Category == "生日" ? $"{n} 岁" : $"第 {n} 年")
                : string.Empty;

            entries.Add(new RecordEntry(item.Title, item.Category, date, days, item.Pinned, ordinal));
        }

        // 置顶在前，未来按天数升序，已过去的一次性事件排在最后（离现在近的在前）
        RecordView.SetItems(entries
            .OrderByDescending(entry => entry.Pinned)
            .ThenByDescending(entry => entry.Days >= 0)
            .ThenBy(entry => Math.Abs(entry.Days))
            .ToList());
    }

    private void UpdateMonthView()
    {
        if (MonthView is null || _calendar is null)
        {
            return;
        }

        MonthView.DataContext = new MonthGrid(_year, _month, _calendar.Days, _today);
    }

    private void ShiftMonth(int delta)
    {
        var target = new DateOnly(_year, _month, 1).AddMonths(delta);
        _month = target.Month;

        if (target.Year != _year)
        {
            Reload(new DateOnly(target.Year, target.Month, 1));
            return;
        }

        UpdateMonthView();
    }

    private void MoveTo(DateOnly date)
    {
        var dayIndex = Math.Max(0, _calendar.DayIndexOf(date));
        var weekIndex = Math.Max(0, _calendar.WeekIndexOf(date));

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            UpdateLayout();

            if (WeekModeButton?.IsChecked == true)
            {
                WeekView.ScrollToIndex(weekIndex);
            }
            else
            {
                DayView.ScrollToIndex(dayIndex);
            }
        }));
    }

    // ===== 编辑器 =====

    private void OnAddClick(object sender, RoutedEventArgs e)
    {
        if (_quickOpen)
        {
            CloseQuickActions();
            return;
        }

        OpenQuickActions();
    }

    private void OpenQuickActions()
    {
        _quickOpen = true;
        SpinAddGlyph();

        QuickActions.Visibility = Visibility.Visible;
        QuickActions.UpdateLayout();

        var items = QuickActions.Children.OfType<UIElement>().ToList();

        // 从离按钮最近的一项开始，依次向上弹出
        for (var i = items.Count - 1; i >= 0; i--)
        {
            var order = items.Count - 1 - i;

            AnimateQuickItem(items[i], 0, 1, 16, 0,
                TimeSpan.FromMilliseconds(40 * order), TimeSpan.FromMilliseconds(220));
        }
    }

    private void CloseQuickActions()
    {
        if (!_quickOpen)
        {
            return;
        }

        _quickOpen = false;
        SpinAddGlyph();

        var items = QuickActions.Children.OfType<UIElement>().ToList();

        for (var i = items.Count - 1; i >= 0; i--)
        {
            var order = items.Count - 1 - i;

            AnimateQuickItem(items[i], items[i].Opacity, 0, 0, 12,
                TimeSpan.FromMilliseconds(25 * order), TimeSpan.FromMilliseconds(130));
        }

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            QuickActions.Visibility = Visibility.Collapsed;
        };
        timer.Start();
    }

    private static void AnimateQuickItem(
        UIElement item, double fromOpacity, double toOpacity,
        double fromOffset, double toOffset, TimeSpan delay, TimeSpan duration)
    {
        if (item.RenderTransform is not TranslateTransform transform)
        {
            transform = new TranslateTransform();
            item.RenderTransform = transform;
        }

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        item.BeginAnimation(OpacityProperty, null);
        item.Opacity = fromOpacity;
        item.BeginAnimation(OpacityProperty, new DoubleAnimation(fromOpacity, toOpacity, duration)
        {
            BeginTime = delay,
            EasingFunction = ease,
        });

        transform.BeginAnimation(TranslateTransform.YProperty, null);
        transform.Y = fromOffset;
        transform.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(fromOffset, toOffset, duration)
            {
                BeginTime = delay,
                EasingFunction = ease,
            });
    }

    /// <summary>每次点击都让加号转一整圈，作为"展开 / 收起"的反馈。</summary>
    private void SpinAddGlyph()
    {
        AddRotate.BeginAnimation(RotateTransform.AngleProperty, null);
        AddRotate.Angle = 0;

        AddRotate.BeginAnimation(RotateTransform.AngleProperty,
            new DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(380))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut },
            });
    }

    private void OnQuickAdd(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string category })
        {
            return;
        }

        CloseQuickActions();
        OpenEditor(null, _today, category);
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control
            && EditorLayer.Visibility != Visibility.Visible
            && SettingsLayer.Visibility != Visibility.Visible)
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            e.Handled = CloseTopmostLayer();
            return;
        }

        if (e.Key != Key.Enter || EditorLayer.Visibility != Visibility.Visible)
        {
            return;
        }

        // 备注是多行输入，回车留给换行；日期框自己处理回车
        var focused = Keyboard.FocusedElement as DependencyObject;

        if (Keyboard.FocusedElement is TextBox { AcceptsReturn: true } || IsInside(focused, DateBox))
        {
            return;
        }

        e.Handled = true;
        OnEditorSave(this, new RoutedEventArgs());
    }

    /// <summary>从最上层弹层开始关，返回是否真的关了东西。</summary>
    private bool CloseTopmostLayer()
    {
        if (SettingsLayer.Visibility == Visibility.Visible)
        {
            SettingsLayer.Visibility = Visibility.Collapsed;
            return true;
        }

        if (EditorLayer.Visibility == Visibility.Visible)
        {
            CloseEditor();
            return true;
        }

        if (InfoLayer.Visibility == Visibility.Visible)
        {
            InfoLayer.Visibility = Visibility.Collapsed;
            return true;
        }

        if (_quickOpen)
        {
            CloseQuickActions();
            return true;
        }

        return false;
    }

    /// <summary>保存前拦一下明显不对的数据：生日在未来、同名同月日重复。</summary>
    private bool ConfirmAnomalies(string title, DateOnly date, string category)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        if (category == "生日" && date > today)
        {
            var birthday = MessageBox.Show(this, $"生日日期 {date:yyyy-MM-dd} 在未来，确定要保存吗？", "记忆",
                MessageBoxButton.OKCancel, MessageBoxImage.Question);

            if (birthday != MessageBoxResult.OK)
            {
                return false;
            }
        }

        var duplicate = _repository.GetAll().Any(item =>
            item.Id != _editing?.Id &&
            item.Title == title &&
            item.Date.Month == date.Month &&
            item.Date.Day == date.Day);

        if (duplicate)
        {
            var same = MessageBox.Show(this, $"已经有一条「{title}」在 {date.Month} 月 {date.Day} 日，仍要保存吗？", "记忆",
                MessageBoxButton.OKCancel, MessageBoxImage.Question);

            if (same != MessageBoxResult.OK)
            {
                return false;
            }
        }

        return true;
    }

    private void OnWindowPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!_quickOpen)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;

        if (IsInside(source, QuickActions) || IsInside(source, AddButton))
        {
            return;
        }

        CloseQuickActions();
    }

    private static bool IsInside(DependencyObject? node, DependencyObject container)
    {
        while (node is not null)
        {
            if (ReferenceEquals(node, container))
            {
                return true;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return false;
    }

    private void OpenEditor(Anniversary? item, DateOnly? date = null, string? presetCategory = null)
    {
        _editing = item;

        var category = item?.Category ?? presetCategory ?? "纪念日";

        EditorTitle.Text = item is null ? "添加纪念日" : "编辑纪念日";
        TitleBox.Text = item?.Title ?? string.Empty;
        DateBox.SelectedDate = (item?.Date ?? date ?? _today).ToDateTime(TimeOnly.MinValue);
        YearlyBox.IsChecked = item?.Yearly ?? true;
        YearlyBox.IsEnabled = true;
        PinnedBox.IsChecked = item?.Pinned ?? false;
        NoYearBox.IsChecked = item is { HasYear: false };
        NoYearBox.Visibility = Visibility.Visible;
        NoYearHint.Text = "只按「月 / 日」重复，年份仅作占位，不计算年龄";
        UpdateNoYearState();
        NoteBox.Text = item?.Note ?? string.Empty;

        var remind = item?.RemindDaysBefore ?? [0];
        RemindTodayBox.IsChecked = remind.Contains(0);
        Remind1Box.IsChecked = remind.Contains(1);
        Remind3Box.IsChecked = remind.Contains(3);
        Remind7Box.IsChecked = remind.Contains(7);

        SelectCategory(category);

        if (item is null)
        {
            ApplyCategoryPreset(category);
        }
        else
        {
            ApplyCategoryText(category);
        }

        DeleteButton.Visibility = item is null ? Visibility.Collapsed : Visibility.Visible;

        EditorLayer.Visibility = Visibility.Visible;
        TitleBox.Focus();
        TitleBox.SelectAll();
    }

    /// <summary>标题占位与日期标签随分类变化。</summary>
    private void ApplyCategoryText(string category)
    {
        TitlePlaceholder.Text = category switch
        {
            "生日" => "例如：妈妈",
            "纪念日" => "例如：结婚纪念日",
            "节日" => "例如：春节",
            _ => "例如：搬家的日子",
        };

        DateLabel.Text = category == "生日" ? "生日" : "日期";
    }

    /// <summary>
    /// 新建时按分类给默认值：节日每年重复且不计算年份，所以锁定「每年循环」与「不记得年份」。
    /// </summary>
    private void ApplyCategoryPreset(string category)
    {
        ApplyCategoryText(category);

        var festival = category == "节日";

        YearlyBox.IsChecked = true;
        YearlyBox.IsEnabled = !festival;

        NoYearBox.Visibility = festival ? Visibility.Collapsed : Visibility.Visible;
        NoYearBox.IsChecked = festival;
        NoYearBox.IsEnabled = !festival;

        NoYearHint.Text = festival
            ? "节日每年重复，不计算年份"
            : "只按「月 / 日」重复，年份仅作占位，不计算年龄";

        NoYearHint.Visibility = festival || NoYearBox.IsChecked == true
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void SelectCategory(string? category)
    {
        CategoryBox.SelectedIndex = 1;

        if (category is null)
        {
            return;
        }

        foreach (var entry in CategoryBox.Items)
        {
            if (entry is ComboBoxItem { Content: string text } && text == category)
            {
                CategoryBox.SelectedItem = entry;
                return;
            }
        }
    }

    private void CloseEditor()
    {
        EditorLayer.Visibility = Visibility.Collapsed;
        _editing = null;
    }

    private void OnEditorBackdrop(object sender, MouseButtonEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, EditorLayer))
        {
            CloseEditor();
        }
    }

    private void OnEditorCancel(object sender, RoutedEventArgs e) => CloseEditor();

    private void OnYearlyChanged(object sender, RoutedEventArgs e) => UpdateNoYearState();

    private void OnNoYearChanged(object sender, RoutedEventArgs e) => UpdateNoYearState();

    /// <summary>「不记得年份」只在每年循环时才有意义，否则一条一次性事件没有日期可放。</summary>
    private void UpdateNoYearState()
    {
        if (NoYearBox is null || NoYearHint is null)
        {
            return;
        }

        var yearly = YearlyBox?.IsChecked == true;
        NoYearBox.IsEnabled = yearly;

        if (!yearly)
        {
            NoYearBox.IsChecked = false;
        }

        NoYearHint.Visibility = NoYearBox.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnEditorSave(object sender, RoutedEventArgs e)
    {
        var title = TitleBox.Text.Trim();

        if (title.Length == 0)
        {
            MessageBox.Show(this, "标题不能为空。", "记忆", MessageBoxButton.OK, MessageBoxImage.Information);
            TitleBox.Focus();
            return;
        }

        if (DateBox.SelectedDate is not { } selected)
        {
            MessageBox.Show(this, "请选择日期。", "记忆", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var date = DateOnly.FromDateTime(selected);
        var category = (CategoryBox.SelectedItem as ComboBoxItem)?.Content as string ?? "纪念日";
        var yearly = YearlyBox.IsChecked == true;
        var hasYear = NoYearBox.IsChecked != true;
        var pinned = PinnedBox.IsChecked == true;
        var note = NoteBox.Text.Trim();

        var remindDays = new List<int>();
        if (RemindTodayBox.IsChecked == true) remindDays.Add(0);
        if (Remind1Box.IsChecked == true) remindDays.Add(1);
        if (Remind3Box.IsChecked == true) remindDays.Add(3);
        if (Remind7Box.IsChecked == true) remindDays.Add(7);
        if (remindDays.Count == 0)
        {
            remindDays.Add(0);
        }

        if (!ConfirmAnomalies(title, date, category))
        {
            return;
        }

        if (_editing is null)
        {
            _repository.Add(new Anniversary
            {
                Title = title,
                Category = category,
                Date = date,
                Yearly = yearly,
                HasYear = hasYear,
                Pinned = pinned,
                Note = note,
                RemindDaysBefore = remindDays.ToArray(),
            });
        }
        else
        {
            _editing.Title = title;
            _editing.Category = category;
            _editing.Date = date;
            _editing.Yearly = yearly;
            _editing.HasYear = hasYear;
            _editing.Pinned = pinned;
            _editing.Note = note;
            _editing.RemindDaysBefore = remindDays.ToArray();
            _repository.Update(_editing);
        }

        var anchor = AnchorFor(date, yearly);

        CloseEditor();
        Reload(anchor);
    }

    private void OnEditorDelete(object sender, RoutedEventArgs e)
    {
        if (_editing is Anniversary item)
        {
            DeleteWithUndo(item);
        }
    }

    // ===== 删除撤销 =====

    private void DeleteWithUndo(Anniversary item)
    {
        _repository.Remove(item.Id);
        _deleted = item;

        CloseEditor();
        InfoLayer.Visibility = Visibility.Collapsed;

        // 删除后留在原处，不要跳到那条记录的年份
        Reload();

        UndoText.Text = $"已删除「{item.Title}」";
        UndoBar.Visibility = Visibility.Visible;

        _undoTimer?.Stop();
        _undoTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        _undoTimer.Tick += (_, _) =>
        {
            _undoTimer?.Stop();
            UndoBar.Visibility = Visibility.Collapsed;
            _deleted = null;
        };
        _undoTimer.Start();
    }

    private void OnUndoDelete(object sender, RoutedEventArgs e)
    {
        _undoTimer?.Stop();
        UndoBar.Visibility = Visibility.Collapsed;

        if (_deleted is null)
        {
            return;
        }

        _repository.Add(_deleted);
        _deleted = null;
        Reload();
    }

    /// <summary>
    /// 保存后要停在能看见这条记录的地方：循环纪念日停在"当前年份的发生日"，
    /// 一次性纪念日停在它自身的日期（会顺带切到那一年）。
    /// </summary>
    private DateOnly AnchorFor(DateOnly date, bool yearly)
    {
        if (!yearly)
        {
            return date;
        }

        var year = Math.Clamp(Math.Max(date.Year, _year), CalendarViewModel.MinYear, CalendarViewModel.MaxYear);
        return AnniversaryCalculator.SafeDate(year, date.Month, date.Day);
    }

    // ===== 设置 =====

    private void OnOpenSettings(object sender, RoutedEventArgs e)
    {
        LoadSettingsIntoControls();
        SettingsLayer.Visibility = Visibility.Visible;
    }

    private void OnCloseSettings(object sender, RoutedEventArgs e)
        => SettingsLayer.Visibility = Visibility.Collapsed;

    private void OnSettingsBackdrop(object sender, MouseButtonEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, SettingsLayer))
        {
            SettingsLayer.Visibility = Visibility.Collapsed;
        }
    }

    private void OnSettingsChanged(object sender, RoutedEventArgs e)
    {
        if (_loadingSettings)
        {
            return;
        }

        // 保持同一个 AppSettings 实例，提醒服务用的是同一个对象
        _settings.CopyFrom(ReadControls());

        // 开机自启要写注册表，失败时回滚复选框，别让界面和系统状态不一致
        if (!ApplyAutoStartIfChanged(showError: true))
        {
            return;
        }

        SettingsApplier.Apply(_settings);
        _settingsStore.Save(_settings);
        UpdateSettingLabels();
    }

    private void OnResetSettings(object sender, RoutedEventArgs e)
    {
        _settings.CopyFrom(AppSettings.CreateDefault());

        if (!ApplyAutoStartIfChanged(showError: true))
        {
            return;
        }

        SettingsApplier.Apply(_settings);
        _settingsStore.Save(_settings);
        LoadSettingsIntoControls();
    }

    private bool ApplyAutoStartIfChanged(bool showError)
    {
        if (_settings.AutoStart == _appliedAutoStart)
        {
            return true;
        }

        if (AutoStartService.TryApply(_settings.AutoStart, out var error))
        {
            _appliedAutoStart = _settings.AutoStart;
            return true;
        }

        if (showError)
        {
            MessageBox.Show(this, $"无法修改开机启动项：{error}", "记忆",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        _loadingSettings = true;
        AutoStartBox.IsChecked = _appliedAutoStart;
        _settings.AutoStart = _appliedAutoStart;
        _loadingSettings = false;

        return false;
    }

    private AppSettings ReadControls() => new()
    {
        ScrollBarWidth = WidthSlider.Value,
        ScrollThumbMinHeight = ThumbSlider.Value,
        RowsPerNotch = RowsSlider.Value,
        EasingSeconds = EaseSlider.Value,
        AutoStart = AutoStartBox.IsChecked == true,
        ReminderHour = (int)Math.Round(ReminderSlider.Value),
        ScrollBarContrast = ContrastDark.IsChecked == true
            ? ScrollContrast.Dark
            : ContrastLight.IsChecked == true
                ? ScrollContrast.Light
                : ScrollContrast.Normal,
    };

    private void LoadSettingsIntoControls()
    {
        _loadingSettings = true;

        WidthSlider.Value = _settings.ScrollBarWidth;
        ThumbSlider.Value = _settings.ScrollThumbMinHeight;
        RowsSlider.Value = _settings.RowsPerNotch;
        EaseSlider.Value = _settings.EasingSeconds;
        AutoStartBox.IsChecked = _settings.AutoStart;
        ReminderSlider.Value = _settings.ReminderHour;

        ContrastLight.IsChecked = _settings.ScrollBarContrast == ScrollContrast.Light;
        ContrastNormal.IsChecked = _settings.ScrollBarContrast == ScrollContrast.Normal;
        ContrastDark.IsChecked = _settings.ScrollBarContrast == ScrollContrast.Dark;

        _loadingSettings = false;
        UpdateSettingLabels();
    }

    private void UpdateSettingLabels()
    {
        WidthValue.Text = $"{WidthSlider.Value:0} px";
        ThumbValue.Text = $"{ThumbSlider.Value:0} px";
        RowsValue.Text = $"{RowsSlider.Value:0.0} 行";
        EaseValue.Text = $"{EaseSlider.Value:0.00} 秒";
        ReminderValue.Text = $"{(int)Math.Round(ReminderSlider.Value):00}:00";
    }

    /// <summary>允许真正关闭窗口（托盘菜单退出时调用）。</summary>
    public void AllowClose()
    {
        _allowClose = true;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            Hide();
            HiddenToTray?.Invoke(this, EventArgs.Empty);
            return;
        }

        base.OnClosing(e);
    }
}
