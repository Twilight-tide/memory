using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Memory.App.ViewModels;

namespace Memory.App.Views;

public partial class RecordListView : UserControl
{
    public RecordListView()
    {
        InitializeComponent();
    }

    public event EventHandler<DateOnly>? DayActivated;

    public void SetItems(IReadOnlyList<RecordEntry> entries)
    {
        Items.ItemsSource = entries;
        Summary.Text = entries.Count == 0 ? "还没有记录" : $"共 {entries.Count} 条 · 按下次日期排序";
    }

    private void OnRowClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: RecordEntry entry })
        {
            DayActivated?.Invoke(this, entry.Date);
        }
    }
}
