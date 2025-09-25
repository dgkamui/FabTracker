Imports System.Drawing.Text
Imports System.Runtime.InteropServices

Module FontLoader
    Public RobotoFont As FontFamily
    Private PrivateFonts As New PrivateFontCollection()

    Public Sub LoadRobotoFont()
        ' Get font bytes from the resource
        Dim fontBytes() As Byte = My.Resources.Roboto_Regular ' your resource name
        Dim fontPtr As IntPtr = Marshal.AllocCoTaskMem(fontBytes.Length)
        Marshal.Copy(fontBytes, 0, fontPtr, fontBytes.Length)

        ' Add font to PrivateFontCollection
        PrivateFonts.AddMemoryFont(fontPtr, fontBytes.Length)
        RobotoFont = PrivateFonts.Families(0)

        ' Free memory pointer
        Marshal.FreeCoTaskMem(fontPtr)
    End Sub
End Module
