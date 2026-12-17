using System.Text;
using TodoListApp.Models;

namespace TodoListApp.Services;

public static class FileManager
{
    public static void EnsureDataDirectory(string dirPath) => Directory.CreateDirectory(dirPath);

    public static void SaveProfile(Profile profile, string filePath)
    {
        string[] lines = { profile.FirstName, profile.LastName, profile.BirthYear.ToString() };
        File.WriteAllLines(filePath, lines, Encoding.UTF8);
    }

    public static Profile LoadProfile(string filePath)
    {
        string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
        if (lines.Length < 3 || !int.TryParse(lines[2], out int birthYear))
            throw new InvalidDataException("Файл профиля имеет неверный формат.");
        return new Profile(lines[0], lines[1], birthYear);
    }

    public static void SaveTodos(TodoList todos, string filePath)
    {
        var lines = new List<string> { "Index;Text;Status;LastUpdate" };
        int index = 0;
        foreach (TodoItem item in todos)
        {
            string text = item.Text.Replace("\\", "\\\\").Replace("\r", "")
                .Replace("\n", "\\n").Replace(";", "\\;");
            lines.Add($"{index};{text};{item.Status};{item.LastUpdate:O}");
            index++;
        }
        File.WriteAllLines(filePath, lines, new UTF8Encoding(false));
    }

    public static TodoList LoadTodos(string filePath)
    {
        var todos = new TodoList();
        string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
        foreach (string line in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            string[] parts = SplitCsvLine(line);
            if (parts.Length != 4) continue;
            if (!Enum.TryParse(parts[2], true, out TodoStatus status)) status = TodoStatus.NotStarted;
            if (!DateTime.TryParse(parts[3], null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime date))
                date = DateTime.Now;
            string text = parts[1].Replace("\\;", ";").Replace("\\n", "\n").Replace("\\\\", "\\");
            todos.Add(new TodoItem(text, status, date));
        }
        return todos;
    }

    private static string[] SplitCsvLine(string line)
    {
        var parts = new List<string>();
        var current = new StringBuilder();
        bool escaped = false;
        foreach (char character in line)
        {
            if (escaped)
            {
                current.Append('\\').Append(character);
                escaped = false;
            }
            else if (character == '\\') escaped = true;
            else if (character == ';')
            {
                parts.Add(current.ToString());
                current.Clear();
            }
            else current.Append(character);
        }
        if (escaped) current.Append('\\');
        parts.Add(current.ToString());
        return parts.ToArray();
    }
}
