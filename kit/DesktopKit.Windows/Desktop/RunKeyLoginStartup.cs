using System.Security;
using DesktopKit.Core.Desktop;
using Microsoft.Win32;

namespace DesktopKit.Windows.Desktop;

/// <summary>
/// Starts the app at sign-in through the current user's <c>Run</c> registry key, so it needs no administrator rights. The
/// entry appears in Task Manager and in Settings > Apps > Startup; turning it off there counts as off here as well.
/// </summary>
public sealed class RunKeyLoginStartup : ILoginStartup
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>Where Windows notes the entries the user turned off; the first byte of the value is then odd.</summary>
    private const string ApprovalKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    private readonly string _name;
    private readonly string _arguments;
    private readonly RegistryKey _root;

    /// <param name="name">The entry's name, which Windows shows when it cannot read one from the program file.</param>
    /// <param name="arguments">Passed to the app when Windows starts it, so it can tell such a start from one by the user.</param>
    public RunKeyLoginStartup(string name, string arguments)
        : this(name, arguments, Registry.CurrentUser)
    {
    }

    /// <param name="root">Stands in for HKEY_CURRENT_USER in tests.</param>
    internal RunKeyLoginStartup(string name, string arguments, RegistryKey root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _name = name;
        _arguments = arguments ?? throw new ArgumentNullException(nameof(arguments));
        _root = root ?? throw new ArgumentNullException(nameof(root));
    }

    public bool IsEnabled =>
        Read(RunKey) is string && !(Read(ApprovalKey) is byte[] { Length: > 0 } approval && (approval[0] & 1) != 0);

    public void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            using var run = _root.CreateSubKey(RunKey);
            run.SetValue(_name, CreateCommand(Environment.ProcessPath!, _arguments));
        }
        else
        {
            Delete(RunKey);
        }

        // Without a note of its own, an entry is on.
        Delete(ApprovalKey);
    }

    public void Repair()
    {
        try
        {
            if (IsEnabled && !File.Exists(GetProgram((string)Read(RunKey)!)))
            {
                SetEnabled(true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            // Not allowed here (a managed computer): no reason to keep the app from starting.
        }
    }

    internal static string CreateCommand(string program, string arguments) => $"\"{program}\" {arguments}";

    /// <summary>The program a command from <see cref="CreateCommand"/> starts; empty for any other command.</summary>
    internal static string GetProgram(string command) =>
        command.Split('"') is ["", var program, _, ..] ? program : string.Empty;

    private object? Read(string key)
    {
        using var opened = _root.OpenSubKey(key);
        return opened?.GetValue(_name);
    }

    private void Delete(string key)
    {
        using var opened = _root.OpenSubKey(key, writable: true);
        opened?.DeleteValue(_name, throwOnMissingValue: false);
    }
}
