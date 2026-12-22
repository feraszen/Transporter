using System.Runtime.InteropServices;

namespace Transporter;

internal sealed record CopyLocation(string Name, string? LocalPath, object? ShellObject)
{
    public static CopyLocation Local(string path) => new(Path.GetFileName(path), path, null);
    public static CopyLocation FromShell(object item, string name) => new(name, null, item);
}

// Portable-device FolderItem.Path values are not reliable parsing names.
// Retain the original shell object and obtain its absolute PIDL instead.
internal static class BatchCopy
{
    public static bool Copy(IReadOnlyList<CopyLocation> sources, CopyLocation destination, IntPtr owner)
    {
        if (sources.Count == 0) throw new ArgumentException("No files were selected for copying.");
        var items = new List<IShellItem>();
        IShellItem? target = null;
        IFileOperation? operation = null;
        string stage = "Preparing destination folder";
        try
        {
            target = Resolve(destination);
            // Resolve the entire selection before starting any file operations.
            foreach (CopyLocation source in sources)
            {
                stage = $"Preparing item: {source.Name}";
                items.Add(Resolve(source));
            }
            stage = "Creating transfer operation";
            operation = (IFileOperation)new FileOperation();
            operation.SetOwnerWindow(owner);
            // FOF_RENAMEONCOLLISION: preserve existing destination items by keeping another copy.
            // Do not set silent, no-confirmation or security-prompt suppression flags.
            operation.SetOperationFlags(0x0008);
            for (int i = 0; i < items.Count; i++)
            {
                stage = $"Queuing item: {sources[i].Name}";
                operation.CopyItem(items[i], target, null, IntPtr.Zero);
            }
            stage = "Performing transfer";
            operation.PerformOperations();
            operation.GetAnyOperationsAborted(out bool aborted);
            return !aborted;
        }
        catch (Exception ex)
        {
            throw new IOException($"{stage}\nError code: 0x{ex.HResult:X8}\n{ex.Message}", ex);
        }
        finally
        {
            if (operation is not null) Marshal.FinalReleaseComObject(operation);
            foreach (IShellItem item in items) Marshal.FinalReleaseComObject(item);
            if (target is not null) Marshal.FinalReleaseComObject(target);
        }
    }

    private static IShellItem Resolve(CopyLocation location)
    {
        if (location.ShellObject is not null)
        {
            IntPtr pidl = IntPtr.Zero;
            try
            {
                // Ask the shell object for its identity; do not reparse FolderItem.Path.
                SHGetIDListFromObject(location.ShellObject, out pidl);
                Guid nativeIid = typeof(IShellItem).GUID;
                SHCreateItemFromIDList(pidl, ref nativeIid, out IShellItem nativeItem);
                return nativeItem;
            }
            finally { if (pidl != IntPtr.Zero) Marshal.FreeCoTaskMem(pidl); }
        }
        string? path = location.LocalPath;
        if (string.IsNullOrWhiteSpace(path)) throw new IOException("A selected item could not be accessed. Reopen the phone folder.");
        path = LocalPathSafety.Validate(path);
        Guid iid = typeof(IShellItem).GUID;
        SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out IShellItem item);
        return item;
    }

    [DllImport("shell32.dll", ExactSpelling = true, PreserveSig = false)]
    private static extern void SHGetIDListFromObject(
        [MarshalAs(UnmanagedType.IUnknown)] object shellObject, out IntPtr pidl);

    [DllImport("shell32.dll", ExactSpelling = true, PreserveSig = false)]
    private static extern void SHCreateItemFromIDList(IntPtr pidl, ref Guid iid,
        [MarshalAs(UnmanagedType.Interface)] out IShellItem item);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern void SHCreateItemFromParsingName(
        [MarshalAs(UnmanagedType.LPWStr)] string path, IntPtr bindingContext,
        ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItem item);

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(IntPtr context, ref Guid handler, ref Guid iid, out IntPtr result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint kind, out IntPtr name);
        void GetAttributes(uint mask, out uint attributes);
        void Compare(IShellItem other, uint hint, out int order);
    }

    [ComImport, Guid("3AD05575-8857-4850-9277-11B85BDB8E09")]
    private class FileOperation { }

    // All slots are declared in their native vtable order, including unused methods.
    [ComImport, Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOperation
    {
        void Advise(IntPtr sink, out uint cookie);
        void Unadvise(uint cookie);
        void SetOperationFlags(uint flags);
        void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string message);
        void SetProgressDialog(IntPtr dialog);
        void SetProperties(IntPtr properties);
        void SetOwnerWindow(IntPtr owner);
        void ApplyPropertiesToItem(IShellItem item);
        void ApplyPropertiesToItems([MarshalAs(UnmanagedType.IUnknown)] object items);
        void RenameItem(IShellItem item, [MarshalAs(UnmanagedType.LPWStr)] string name, IntPtr sink);
        void RenameItems([MarshalAs(UnmanagedType.IUnknown)] object items, [MarshalAs(UnmanagedType.LPWStr)] string name);
        void MoveItem(IShellItem item, IShellItem destination, [MarshalAs(UnmanagedType.LPWStr)] string? name, IntPtr sink);
        void MoveItems([MarshalAs(UnmanagedType.IUnknown)] object items, IShellItem destination);
        void CopyItem(IShellItem item, IShellItem destination, [MarshalAs(UnmanagedType.LPWStr)] string? name, IntPtr sink);
        void CopyItems([MarshalAs(UnmanagedType.IUnknown)] object items, IShellItem destination);
        void DeleteItem(IShellItem item, IntPtr sink);
        void DeleteItems([MarshalAs(UnmanagedType.IUnknown)] object items);
        void NewItem(IShellItem destination, uint attributes, [MarshalAs(UnmanagedType.LPWStr)] string name,
            [MarshalAs(UnmanagedType.LPWStr)] string? template, IntPtr sink);
        void PerformOperations();
        void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)] out bool aborted);
    }
}
