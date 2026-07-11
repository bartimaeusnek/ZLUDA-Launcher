namespace ZLUDA_Launcher;

using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

[SupportedOSPlatform("windows")]
public static class OpenFileDialogPinvoke
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct OPENFILENAME
    {
        public int lStructSize;
        public IntPtr hwndOwner;
        public IntPtr hInstance;
        public string lpstrFilter;
        public IntPtr lpstrCustomFilter;
        public int nMaxCustFilter;
        public int nFilterIndex;
        public IntPtr lpstrFile;
        public int nMaxFile;
        public IntPtr lpstrFileTitle;
        public int nMaxFileTitle;
        public string lpstrInitialDir;
        public string lpstrTitle;
        public int Flags;
        public short nFileOffset;
        public short nFileExtension;
        public string lpstrDefExt;
        public IntPtr lCustData;
        public IntPtr lpfnHook;
        public string lpTemplateName;
        public IntPtr pvReserved;
        public int dwReserved;
        public int flagsEx;
    }

    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool GetOpenFileNameW(ref OPENFILENAME ofn);

    // Commonly used flags
    private const int OFN_FILEMUSTEXIST = 0x00001000;
    private const int OFN_PATHMUSTEXIST = 0x00000800;
    private const int OFN_EXPLORER      = 0x00080000;
    private const int OFN_NOCHANGEDIR   = 0x00000008;
    
    public static string? Show(string filter, string title)
    {
        const int fileBufferChars = 32768;
        const int titleBufferChars = 260;

        IntPtr fileBuffer = IntPtr.Zero;
        IntPtr titleBuffer = IntPtr.Zero;

        try
        {
            fileBuffer = Marshal.AllocHGlobal(fileBufferChars * 2);
            titleBuffer = Marshal.AllocHGlobal(titleBufferChars * 2);
            
            for (int i = 0; i < fileBufferChars * 2; i++)
                Marshal.WriteByte(fileBuffer, i, 0);
            for (int i = 0; i < titleBufferChars * 2; i++)
                Marshal.WriteByte(titleBuffer, i, 0);
            
            var ofn = new OPENFILENAME
            {
                lStructSize = Marshal.SizeOf<OPENFILENAME>(),
                hwndOwner = 0,
                lpstrFilter = filter is null ? "\0" : filter.Replace('|', '\0') + "\0\0",
                lpstrFile = fileBuffer,
                nMaxFile = fileBufferChars,
                lpstrFileTitle = titleBuffer,
                nMaxFileTitle = titleBufferChars,
                lpstrTitle = title,
                Flags = OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_EXPLORER | OFN_NOCHANGEDIR
            };

            if (GetOpenFileNameW(ref ofn)) return Marshal.PtrToStringUni(ofn.lpstrFile);
            return null;
        }
        finally
        {
            if (fileBuffer != IntPtr.Zero) Marshal.FreeHGlobal(fileBuffer);
            if (titleBuffer != IntPtr.Zero) Marshal.FreeHGlobal(titleBuffer);
        }
    }
}