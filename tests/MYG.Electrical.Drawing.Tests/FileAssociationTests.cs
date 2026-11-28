using System.IO;
using Microsoft.Win32;
using MYG.Electrical.App.Services;

namespace MYG.Electrical.Drawing.Tests;

/// <summary>Dosya ilişkilendirmesi: gerçek kayıt yerine test alt anahtarına yazılır.</summary>
public sealed class FileAssociationTests : IDisposable
{
    private readonly string _root = @"Software\MYG.Electrical.Tests\Classes-" + Guid.NewGuid().ToString("N");

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(_root, throwOnMissingSubKey: false);

    [Fact]
    public void Register_writes_open_command_icon_and_is_idempotent()
    {
        const string exe = @"C:\Users\x\AppData\Local\MYG.Electrical\current\MYG.Electrical.exe";
        Assert.True(FileAssociation.Register(exe, classesKey: _root));
        Assert.Equal($"\"{exe}\" \"%1\"", FileAssociation.OpenCommand(classesKey: _root));
        using (var icon = Registry.CurrentUser.OpenSubKey($@"{_root}\{FileAssociation.ProjectProgId}\DefaultIcon"))
        {
            Assert.Equal($"\"{exe}\",0", icon!.GetValue(string.Empty));
        }
        Assert.False(FileAssociation.Register(exe, classesKey: _root)); // değişiklik yok: Gezgin'e bildirim de yok

        const string moved = @"D:\Apps\MYG.Electrical.exe";
        Assert.True(FileAssociation.Register(moved, classesKey: _root));
        Assert.Equal($"\"{moved}\" \"%1\"", FileAssociation.OpenCommand(classesKey: _root));
    }

    [Fact]
    public void Document_icon_file_next_to_program_is_preferred()
    {
        var dir = Path.Combine(Path.GetTempPath(), "myg-ico-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(dir, "Assets"));
        try
        {
            var exe = Path.Combine(dir, "MYG.Electrical.exe");
            Assert.Equal($"\"{exe}\",0", FileAssociation.IconFor(exe));
            var ico = Path.Combine(dir, "Assets", "myge-file.ico");
            File.WriteAllBytes(ico, [0, 0, 1, 0]);
            Assert.Equal($"\"{ico}\"", FileAssociation.IconFor(exe));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Unregister_removes_only_our_keys()
    {
        const string exe = @"C:\MYG\MYG.Electrical.exe";
        FileAssociation.Register(exe, classesKey: _root);
        FileAssociation.Unregister(exe, classesKey: _root);

        Assert.Null(FileAssociation.OpenCommand(classesKey: _root));
        Assert.Null(Registry.CurrentUser.OpenSubKey($@"{_root}\{FileAssociation.ProjectProgId}"));
        Assert.Null(Registry.CurrentUser.OpenSubKey($@"{_root}\{FileAssociation.ProjectExtension}"));
    }
}
