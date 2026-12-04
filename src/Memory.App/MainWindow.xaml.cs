using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Memory.App.ViewModels;
using Memory.Core.Abstractions;
using Memory.Core.Models;

namespace Memory.App;

public partial class MainWindow : Window
{
    private readonly IAnniversaryRepository _repository;
    private readonly DateOnly _today;

    private CalendarViewModel _calendar;
    private Anniversary? _editing;
    private bool _allowClose;

    public MainWindow(IAnniversaryRepository repository)
    {
        _repository = repository;
        _today = DateOnly.FromDateTime(DateTime.Today);

        InitializeComponent();

        // 标题栏带构建时间，方便确认当前跑的是哪一版
        var buildTime = File.GetLastWriteTime(typeof(MainWindow).Assembly.Location);
        Title = $"记忆  ·  构建 {buildTime:HH:mm:ss}";

        _calendar = BuildCalendar(null);
        DataContext = _calendar;

        DayView.ItemActivated += OnDayActivated;
        Loaded += (_, _) => MoveTo(_today);
    }

    public event EventHandler? HiddenToTray;

    // ===== 日历 =====

    private CalendarViewModel BuildCalendar(string? category)
        => new(_repository.GetAll(), _today, category);

    private string? CurrentCategory()
        => CategoryList?.SelectedItem is ListBoxItem { Content: string text } && text != "全部"
            ? text
            : null;

    private void Reload(DateOnly? anchor = null)
    {
        var visibleTop = WeekModeButton?.IsChecked == true ? WeekView.TopDate() : DayView.TopDate();
        var target = anchor ?? visibleTop ?? _today;

        _calendar = BuildCalendar(CurrentCategory());
        DataContext = _calendar;

        MoveTo(target);
    }

    private void OnCategoryChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        Reload();
    }

    private void OnDayActivated(object? sender, DayRow row)
    {
        if (row.Items.Count > 0)
        {
            OpenEditor(row.Items[0].Source);
            return;
        }

        OpenEditor(null, row.Date);
    }

    // ===== 视图切换与定位 =====

    private void OnViewModeChanged(object sender, RoutedEventArgs e) => ApplyViewMode();

    private void OnGoToday(object sender, RoutedEventArgs e) => MoveTo(_today);

    private void ApplyViewMode()
    {
        if (DayView is null || WeekView is null)
        {
            return;
        }

        var weekMode = WeekModeButton?.IsChecked == true;

        // 记住当前看到的是哪一天，切换粒度后回到同一段日期
        var anchor = weekMode ? DayView.TopDate() : WeekView.TopDate();

        DayView.Visibility = weekMode ? Visibility.Collapsed : Visibility.Visible;
        WeekView.Visibility = weekMode ? Visibility.Visible : Visibility.Collapsed;

        MoveTo(anchor ?? _today);
    }

    private void MoveTo(DateOnly date)
    {
        var index = date.DayNumber - CalendarViewModel.RangeStart.DayNumber;

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            UpdateLayout();

            if (WeekModeButton?.IsChecked == true)
            {
                WeekView.ScrollToIndex(index / 7);
            }
            else
            {
                DayView.ScrollToIndex(index);
            }
        }));
    }

    // ===== 编辑器 =====

    private void OnAddClick(object sender, RoutedEventArgs e) => OpenEditor(null, _today);

    private void OpenEditor(Anniversary? item, DateOnly? date = null)
    {
        _editing = item;

        EditorTitle.Text = item is null ? "添加纪念日" : "编辑纪念日";
        TitleBox.Text = item?.Title ?? string.Empty;
        DateBox.SelectedDate = (item?.Date ?? date ?? _today).ToDateTime(TimeOnly.MinValue);
        YearlyBox.IsChecked = item?.Yearly ?? true;
        NoteBox.Text = item?.Note ?? string.Empty;
        SelectCategory(item?.Category);
        DeleteButton.Visibility = item is null ? Visibility.Collapsed : Visibility.Visible;

        EditorLayer.Visibility = Visibility.Visible;
        TitleBox.Focus();
        TitleBox.SelectAll();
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
        var note = NoteBox.Text.Trim();

        if (_editing is null)
        {
            _repository.Add(new Anniversary
            {
                Title = title,
                Category = category,
                Date = date,
                Yearly = yearly,
                Note = note,
            });
        }
        else
        {
            _editing.Title = title;
            _editing.Category = category;
            _editing.Date = date;
            _editing.Yearly = yearly;
            _editing.Note = note;
            _repository.Update(_editing);
        }

        CloseEditor();
        Reload(date);
    }

    private void OnEditorDelete(object sender, RoutedEventArgs e)
    {
        if (_editing is null)
        {
            return;
        }

        var confirm = MessageBox.Show(this, $"删除「{_editing.Title}」？", "记忆",
            MessageBoxButton.OKCancel, MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.OK)
        {
            return;
        }

        var date = _editing.Date;
        _repository.Remove(_editing.Id);

        CloseEditor();
        Reload(date);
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
