using System.Runtime.InteropServices;

// Our native imports are Windows system libraries, never DLLs beside downloaded files.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
