using DesktopKit.Windows.Desktop;
using Microsoft.Win32;

namespace DesktopKit.Windows.Tests;

/// <summary>Runs against a key of its own under HKEY_CURRENT_USER, so it never touches what really starts at sign-in.</summary>
public sealed class RunKeyLoginStartupTests : IDisposable
{
    private const string Name = "MyApp";
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Approval = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    private readonly string _rootPath = $@"Software\DesktopKit.Tests\{Guid.NewGuid():N}";
    private readonly RegistryKey? _root;

    public RunKeyLoginStartupTests() => _root = OperatingSystem.IsWindows() ? Registry.CurrentUser.CreateSubKey(_rootPath) : null;

    [Fact]
    public void Is_off_until_turned_on_and_can_be_turned_off_again()
    {
        var startup = Create();
        Assert.False(startup.IsEnabled);

        startup.SetEnabled(true);
        Assert.True(startup.IsEnabled);
        Assert.Equal($"\"{Environment.ProcessPath}\" --background", Get(Run));

        startup.SetEnabled(false);
        Assert.False(startup.IsEnabled);
        Assert.Null(Get(Run));
    }

    [Fact]
    public void Turned_off_in_task_manager_counts_as_off_and_turning_it_on_here_overrules_that()
    {
        var startup = Create();
        startup.SetEnabled(true);
        Set(Approval, new byte[] { 3, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8 });
        Assert.False(startup.IsEnabled);

        startup.SetEnabled(true);

        Assert.True(startup.IsEnabled);
    }

    [Fact]
    public void Repair_points_an_entry_whose_program_is_gone_at_this_one()
    {
        var startup = Create();
        Set(Run, @"""C:\gone\MyApp.exe"" --background");

        startup.Repair();

        Assert.Equal(RunKeyLoginStartup.CreateCommand(Environment.ProcessPath!, "--background"), Get(Run));
    }

    [Fact]
    public void Repair_leaves_other_entries_alone()
    {
        var startup = Create();
        startup.Repair();
        Assert.Null(Get(Run)); // Off stays off.

        var otherCopy = RunKeyLoginStartup.CreateCommand(typeof(RunKeyLoginStartup).Assembly.Location, "--background");
        Set(Run, otherCopy);
        startup.Repair();
        Assert.Equal(otherCopy, Get(Run));
    }

    [Theory]
    [InlineData(@"""C:\My Apps\MyApp.exe"" --background", @"C:\My Apps\MyApp.exe")]
    [InlineData(@"C:\MyApp.exe --background", "")]
    public void Reads_the_program_from_a_command(string command, string expected) =>
        Assert.Equal(expected, RunKeyLoginStartup.GetProgram(command));

    public void Dispose()
    {
        if (_root is not null)
        {
            _root.Dispose();
            Registry.CurrentUser.DeleteSubKeyTree(_rootPath);
        }
    }

    private RunKeyLoginStartup Create()
    {
        Assert.SkipUnless(_root is not null, "Needs the Windows registry.");
        return new RunKeyLoginStartup(Name, "--background", _root!);
    }

    private object? Get(string key)
    {
        using var opened = _root!.OpenSubKey(key);
        return opened?.GetValue(Name);
    }

    private void Set(string key, object value)
    {
        using var created = _root!.CreateSubKey(key);
        created.SetValue(Name, value);
    }
}
