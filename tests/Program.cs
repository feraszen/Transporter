using System.Runtime.InteropServices;
using Transporter;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        if (!OperatingSystem.IsWindows())
        {
            Console.Error.WriteLine("These integration tests require Windows Shell.");
            return 2;
        }
        string root = Path.Combine(Path.GetTempPath(), "Transporter-Tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        object? shellObject = null;
        try
        {
            string source = Directory.CreateDirectory(Path.Combine(root, "source")).FullName;
            string target = Directory.CreateDirectory(Path.Combine(root, "download")).FullName;
            string upload = Directory.CreateDirectory(Path.Combine(root, "upload")).FullName;
            File.WriteAllText(Path.Combine(source, "صورة;01.txt"), "selected unicode filename");
            File.WriteAllBytes(Path.Combine(source, "video.bin"), Enumerable.Range(0, 8192).Select(i => (byte)i).ToArray());
            File.WriteAllText(Path.Combine(source, "not-selected.txt"), "must not be copied");
            Directory.CreateDirectory(Path.Combine(source, "album"));
            File.WriteAllText(Path.Combine(source, "album", "nested.txt"), "recursive copy");
            shellObject = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
            dynamic shell = shellObject;
            dynamic sourceFolder = shell.NameSpace(source);
            string[] names = { "صورة;01.txt", "video.bin", "album" };
            var selected = names.Select(name => CopyLocation.FromShell((object)sourceFolder.ParseName(name), name)).ToArray();
            Assert(BatchCopy.Copy(selected, CopyLocation.Local(target), IntPtr.Zero), "Download unexpectedly aborted");
            Assert(File.ReadAllText(Path.Combine(target, names[0])) == "selected unicode filename", "Unicode filename/content");
            Assert(File.ReadAllBytes(Path.Combine(target, names[1])).SequenceEqual(File.ReadAllBytes(Path.Combine(source, names[1]))), "Binary content");
            Assert(File.ReadAllText(Path.Combine(target, "album", "nested.txt")) == "recursive copy", "Folder recursion");
            Assert(!File.Exists(Path.Combine(target, "not-selected.txt")), "Unselected file was copied");
            Console.WriteLine("PASS: shell-object sources, multi-selection, Unicode names, exact selection and recursive folders.");

            dynamic uploadFolder = shell.NameSpace(upload);
            var localSources = names.Take(2).Select(name => CopyLocation.Local(Path.Combine(source, name))).ToArray();
            Assert(BatchCopy.Copy(localSources, CopyLocation.FromShell((object)uploadFolder.Self, "upload"), IntPtr.Zero), "Upload unexpectedly aborted");
            foreach (string name in names.Take(2))
                Assert(File.ReadAllBytes(Path.Combine(upload, name)).SequenceEqual(File.ReadAllBytes(Path.Combine(source, name))), "Upload content: " + name);
            Console.WriteLine("PASS: native shell-object destination and batch upload.");

            string collisionTarget = Directory.CreateDirectory(Path.Combine(root, "collision")).FullName;
            string sentinel = Path.Combine(collisionTarget, "video.bin");
            File.WriteAllText(sentinel, "existing destination must stay unchanged");
            Assert(BatchCopy.Copy(new[] { CopyLocation.Local(Path.Combine(source, "video.bin")) }, CopyLocation.Local(collisionTarget), IntPtr.Zero), "Collision copy aborted");
            Assert(File.ReadAllText(sentinel) == "existing destination must stay unchanged", "Existing destination was overwritten");
            Assert(Directory.GetFiles(collisionTarget).Any(path => path != sentinel && File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(Path.Combine(source, "video.bin")))), "Renamed copy is missing");
            Assert(File.ReadAllText(Path.Combine(source, names[0])) == "selected unicode filename" && Directory.Exists(Path.Combine(source, "album")), "Source was modified or removed");
            Console.WriteLine("PASS: existing destination preserved, duplicate copied separately and sources retained.");

            foreach (string rejected in new[] { @"\\127.0.0.1\share\file.txt", "relative.txt", Path.Combine(source, "video.bin:stream") })
            {
                bool blocked = false;
                try { LocalPathSafety.Validate(rejected); }
                catch (IOException) { blocked = true; }
                Assert(blocked, "Unsafe local path accepted: " + rejected);
            }
            Console.WriteLine("PASS: network, relative and alternate data stream paths rejected before copying.");

            string invalidTarget = Directory.CreateDirectory(Path.Combine(root, "preflight")).FullName;
            try
            {
                BatchCopy.Copy(new[] { selected[0], CopyLocation.Local(Path.Combine(root, "missing-file")) }, CopyLocation.Local(invalidTarget), IntPtr.Zero);
                throw new InvalidOperationException("Missing source was accepted");
            }
            catch (IOException ex)
            {
                Assert(ex.Message.Contains("missing-file") && ex.Message.Contains("0x"), "Error lacks item/stage/HRESULT");
                Assert(!Directory.EnumerateFileSystemEntries(invalidTarget).Any(), "Preflight copied some files before resolving all sources");
            }
            Console.WriteLine("PASS: invalid source stops the batch before copying; error contains stage and HRESULT.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally
        {
            if (shellObject is not null) Marshal.FinalReleaseComObject(shellObject);
            // Retain test artifacts on failure for inspection; never touch user data.
            Console.WriteLine("Test files: " + root);
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
