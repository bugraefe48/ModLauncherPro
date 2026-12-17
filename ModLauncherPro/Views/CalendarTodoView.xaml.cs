using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ModLauncherPro.Views;

public partial class CalendarTodoView : UserControl
{
    AppData? data;
    Action? saveData;

    public CalendarTodoView()
    {
        InitializeComponent();
    }

    public void Initialize(AppData data, Action saveData)
    {
        this.data = data;
        this.saveData = saveData;
        EventCalendar.SelectedDate = DateTime.Today;
        TodoList.ItemsSource = data.TodoItems;
        RefreshCalendarList();
        RefreshTodoProgress();
    }

    void RefreshCalendarList()
    {
        if (data == null) return;
        CalendarEventsList.ItemsSource = data.CalendarEvents
            .OrderBy(ev => ev.Date.Date)
            .ToList();
    }

    void RefreshTodoProgress()
    {
        if (data == null) return;
        int total = data.TodoItems.Count;
        int done = data.TodoItems.Count(t => t.IsDone);
        TodoProgressText.Text = $"{done} / {total}";
        TodoProgressBar.Value = total == 0 ? 0 : (done * 100.0 / total);
    }

    void AddCalendarEvent_Click(object sender, RoutedEventArgs e) => AddEventFromInput();

    void EventTitleBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) AddEventFromInput();
    }

    void AddEventFromInput()
    {
        if (data == null || string.IsNullOrWhiteSpace(EventTitleBox.Text)) return;
        var date = EventCalendar.SelectedDate ?? DateTime.Today;
        var category = (EventCategoryBox.SelectedItem as ComboBoxItem)?.Content as string ?? "Sınav";

        data.CalendarEvents.Add(new CalendarEvent
        {
            Title = EventTitleBox.Text.Trim(),
            Date = date,
            Category = category
        });
        EventTitleBox.Text = "";
        saveData?.Invoke();
        RefreshCalendarList();
    }

    void RemoveCalendarEvent_Click(object sender, RoutedEventArgs e)
    {
        if (data != null && (sender as FrameworkElement)?.Tag is CalendarEvent ev)
        {
            data.CalendarEvents.Remove(ev);
            saveData?.Invoke();
            RefreshCalendarList();
        }
    }

    void AddTodo_Click(object sender, RoutedEventArgs e) => AddTodoFromInput();

    void TodoInputBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) AddTodoFromInput();
    }

    void AddTodoFromInput()
    {
        if (data == null || string.IsNullOrWhiteSpace(TodoInputBox.Text)) return;
        data.TodoItems.Add(new TodoItem { Title = TodoInputBox.Text.Trim() });
        TodoInputBox.Text = "";
        saveData?.Invoke();
        RefreshTodoProgress();
    }

    void TodoCheck_Click(object sender, RoutedEventArgs e)
    {
        saveData?.Invoke();
        RefreshTodoProgress();
    }

    void RemoveTodo_Click(object sender, RoutedEventArgs e)
    {
        if (data != null && (sender as FrameworkElement)?.Tag is TodoItem item)
        {
            data.TodoItems.Remove(item);
            saveData?.Invoke();
            RefreshTodoProgress();
        }
    }

    void ClearCompleted_Click(object sender, RoutedEventArgs e)
    {
        if (data == null) return;
        var completed = data.TodoItems.Where(t => t.IsDone).ToList();
        if (completed.Count == 0) return;
        foreach (var item in completed)
            data.TodoItems.Remove(item);
        saveData?.Invoke();
        RefreshTodoProgress();
    }
}
