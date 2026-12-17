using TodoListApp.Models;
using TodoListApp.Services;

namespace TodoListApp.Commands;

public interface ICommand
{
    void Execute();
    void Unexecute();
}

public interface IStateChangingCommand : ICommand { }

internal static class CommandStorage
{
    public static void Save() => Program.SaveData();
}

public sealed class AddCommand : IStateChangingCommand
{
    private readonly string? _text;
    private readonly bool _multiline;
    private TodoItem? _addedItem;

    public AddCommand(string? text, bool multiline) { _text = text; _multiline = multiline; }

    public void Execute()
    {
        // При повторном выполнении после undo используем тот же объект,
        // чтобы не запрашивать текст заново и не менять дату создания.
        _addedItem ??= new TodoItem(_text ?? ReadText());
        AppInfo.Todos.Add(_addedItem);
        CommandStorage.Save();
        Console.WriteLine("Задача добавлена.");
    }

    private string ReadText()
    {
        if (!_multiline) return Console.ReadLine() ?? string.Empty;
        Console.WriteLine("Введите строки задачи. Для завершения введите !end:");
        var lines = new List<string>();
        while (true)
        {
            string? line = Console.ReadLine();
            if (line is null || line == "!end") break;
            lines.Add(line);
        }
        return string.Join("\n", lines);
    }

    public void Unexecute()
    {
        if (_addedItem is null) return;
        int index = -1;
        for (int i = 0; i < AppInfo.Todos.Count; i++)
            if (ReferenceEquals(AppInfo.Todos[i], _addedItem)) { index = i; break; }
        if (index >= 0) AppInfo.Todos.Delete(index);
        CommandStorage.Save();
    }
}

public sealed class ViewCommand : ICommand
{
    private readonly bool _showIndex, _showStatus, _showDate;
    public ViewCommand(bool showIndex, bool showStatus, bool showDate)
    { _showIndex = showIndex; _showStatus = showStatus; _showDate = showDate; }
    public void Execute() => AppInfo.Todos.View(_showIndex, _showStatus, _showDate);
    public void Unexecute() { }
}

public sealed class ReadCommand : ICommand
{
    private readonly int _index;
    public ReadCommand(int index) => _index = index;
    public void Execute() => Console.WriteLine(AppInfo.Todos.GetItem(_index).GetFullInfo());
    public void Unexecute() { }
}

public sealed class DeleteCommand : IStateChangingCommand
{
    private readonly int _index;
    private TodoItem? _deletedItem;
    public DeleteCommand(int index) => _index = index;
    public void Execute()
    {
        _deletedItem = AppInfo.Todos.Delete(_index);
        CommandStorage.Save();
        Console.WriteLine("Задача удалена.");
    }
    public void Unexecute()
    {
        if (_deletedItem is null) return;
        AppInfo.Todos.Insert(Math.Min(_index, AppInfo.Todos.Count), _deletedItem);
        CommandStorage.Save();
    }
}

public sealed class UpdateCommand : IStateChangingCommand
{
    private readonly int _index;
    private readonly string _newText;
    private string? _oldText;
    private TodoStatus _oldStatus;
    private DateTime _oldDate;
    public UpdateCommand(int index, string newText) { _index = index; _newText = newText; }
    public void Execute()
    {
        TodoItem item = AppInfo.Todos.GetItem(_index);
        _oldText ??= item.Text;
        _oldStatus = item.Status;
        _oldDate = item.LastUpdate;
        item.UpdateText(_newText);
        CommandStorage.Save();
        Console.WriteLine("Задача обновлена.");
    }
    public void Unexecute()
    {
        if (_oldText is null) return;
        AppInfo.Todos.GetItem(_index).Restore(_oldText, _oldStatus, _oldDate);
        CommandStorage.Save();
    }
}

public sealed class StatusCommand : IStateChangingCommand
{
    private readonly int _index;
    private readonly TodoStatus _newStatus;
    private TodoStatus _oldStatus;
    private DateTime _oldDate;
    private bool _captured;
    public StatusCommand(int index, TodoStatus status) { _index = index; _newStatus = status; }
    public void Execute()
    {
        TodoItem item = AppInfo.Todos.GetItem(_index);
        if (!_captured) { _oldStatus = item.Status; _oldDate = item.LastUpdate; _captured = true; }
        item.SetStatus(_newStatus);
        CommandStorage.Save();
        Console.WriteLine("Статус изменён.");
    }
    public void Unexecute()
    {
        if (!_captured) return;
        TodoItem item = AppInfo.Todos.GetItem(_index);
        item.Restore(item.Text, _oldStatus, _oldDate);
        CommandStorage.Save();
    }
}

public sealed class ProfileCommand : ICommand
{
    public void Execute() => Console.WriteLine(AppInfo.CurrentProfile.GetInfo());
    public void Unexecute() { }
}

public sealed class HelpCommand : ICommand
{
    public void Execute()
    {
        Console.WriteLine("Доступные команды:");
        Console.WriteLine("add [текст] [--multiline|-m] — добавить задачу; в многострочном режиме завершите ввод !end");
        Console.WriteLine("view [-i] [-s] [-d] [-a] — показать задачи (индекс, статус, дату или всё)");
        Console.WriteLine("Примеры флагов: view -is, view --all, add -m.");
        Console.WriteLine("read <idx> — показать полную информацию о задаче");
        Console.WriteLine("update <idx> \"новый текст\" — изменить задачу");
        Console.WriteLine("delete <idx> — удалить задачу");
        Console.WriteLine("status <idx> <NotStarted|InProgress|Completed|Postponed|Failed> — изменить статус");
        Console.WriteLine("profile — показать профиль; undo — отменить; redo — повторить; help — помощь; exit — выход");
    }
    public void Unexecute() { }
}

public sealed class UndoCommand : ICommand
{
    public void Execute()
    {
        if (AppInfo.UndoStack.Count == 0) { Console.WriteLine("Нечего отменять."); return; }
        ICommand command = AppInfo.UndoStack.Pop();
        command.Unexecute();
        AppInfo.RedoStack.Push(command);
        Console.WriteLine("Последнее действие отменено.");
    }
    public void Unexecute() { }
}

public sealed class RedoCommand : ICommand
{
    public void Execute()
    {
        if (AppInfo.RedoStack.Count == 0) { Console.WriteLine("Нечего повторять."); return; }
        ICommand command = AppInfo.RedoStack.Pop();
        command.Execute();
        AppInfo.UndoStack.Push(command);
        Console.WriteLine("Действие повторено.");
    }
    public void Unexecute() { }
}

public sealed class ExitCommand : ICommand
{
    public void Execute() => Program.IsRunning = false;
    public void Unexecute() { }
}
