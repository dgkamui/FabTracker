Imports System.Globalization
Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Threading
Imports System.Timers
Imports System.Windows.Forms
Imports System.Drawing.Text

Public Class AndonWatcher
    Inherits Form

    '=== Fields / members (kept) ===
    Private WithEvents updateTimer As System.Timers.Timer
    Private WithEvents countdownTimer As System.Timers.Timer
    Private WithEvents formatTimer As System.Timers.Timer
    Private WithEvents resizeTimer As New Windows.Forms.Timer()
    Private monitorThread As Thread
    Private cancellationTokenSource As CancellationTokenSource

    Private ReadOnly FilePath As String = "\\shkfile1\BUS-SHK_FAB\TaktTimer\TaktTimerWithAndon v2\FabAndon.txt"
    Private ReadOnly ScheduleFilePath As String = "\\shkfile1\BUS-SHK_FAB\TaktTimer\FabTracker\NewAndonSchedule2.txt"

    Private flashTimer As System.Timers.Timer
    Private flashColor As Color = Color.Empty
    Private timeRemaining As TimeSpan = TimeSpan.Zero
    Private lastResizeTime As DateTime
    Private bindingSource As New BindingSource()
    Private displayDataTable As New DataTable()

    Private scheduleFileWatcher As FileSystemWatcher
    Private scheduleFileLastReadTime As DateTime = DateTime.MinValue
    Private ReadOnly scheduleFileLock As New Object()
    Private allSchedules As List(Of DailySchedule) = New List(Of DailySchedule)()

    Private ReadOnly LocalFilePath As String = Path.Combine(Application.StartupPath, "FabAndon_local.txt")

    Private WithEvents timer1 As New System.Windows.Forms.Timer()

    '=== Nested types (kept) ===
    Public Class IdlePrevention
        <StructLayout(LayoutKind.Sequential)>
        Private Structure INPUT
            Public type As Integer
            Public mi As MOUSEINPUT
        End Structure
        <StructLayout(LayoutKind.Sequential)>
        Private Structure MOUSEINPUT
            Public dx As Integer
            Public dy As Integer
            Public mouseData As Integer
            Public dwFlags As Integer
            Public time As Integer
            Public dwExtraInfo As IntPtr
        End Structure
        Private Const INPUT_MOUSE As Integer = 0
        Private Const MOUSEEVENTF_MOVE As Integer = &H1
        <DllImport("user32.dll", SetLastError:=True)>
        Private Shared Function SendInput(nInputs As Integer, ByRef pInputs As INPUT, cbSize As Integer) As UInteger
        End Function
        Public Shared Sub NoSleepTil()
            Dim input As New INPUT With {
                .type = INPUT_MOUSE,
                .mi = New MOUSEINPUT With {.dx = 0, .dy = 0, .mouseData = 0, .dwFlags = MOUSEEVENTF_MOVE, .time = 0, .dwExtraInfo = IntPtr.Zero}
            }
            SendInput(1, input, Marshal.SizeOf(GetType(INPUT)))
        End Sub
    End Class
    Public Class ScheduleItem
        Public Property Name As String
        Public Property StartTime As TimeSpan
        Public Property EndTime As TimeSpan
    End Class
    Public Class DailySchedule
        Public Property EffectiveDate As Date
        Public Property ShiftName As String
        Public Property ShiftStart As TimeSpan
        Public Property ShiftEnd As TimeSpan
        Public Property Items As List(Of ScheduleItem)
        Public Property ScheduleName As String
    End Class

    '=== Constructor ===
    Public Sub New()
        InitializeComponent()
        formatTimer = New System.Timers.Timer(1000)
        formatTimer.Start()
    End Sub

    '=== LOAD ===
    Private Sub AndonWatcher_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.Text = "FabTracker"
        Me.Icon = My.Resources.eyeball
        FontLoader.LoadRobotoFont()

        SetupDataGridView()
        StartFileWatcher()
        ExecuteQuery()

        ' Initial schedule read + stamp last-read time
        SyncLock scheduleFileLock
            allSchedules = ReadScheduleFromFile(ScheduleFilePath)
            If File.Exists(ScheduleFilePath) Then
                scheduleFileLastReadTime = File.GetLastWriteTime(ScheduleFilePath)
            End If
        End SyncLock

        Dim cycleInfo = GetCurrentCycleAndTimeRemaining()
        UpdateCycleInfo(cycleInfo.currentItem, cycleInfo.timeRemaining)

        ' === layout you already had ===
        Dim formWidth As Integer = Me.ClientSize.Width
        Dim formHeight As Integer = Me.ClientSize.Height

        With panelCycleInfo
            .BackColor = Color.FromArgb(30, 30, 30)
            .Size = New Size(formWidth \ 2 - 20, formHeight \ 2 - 20)
            .Location = New Point(10, formHeight \ 2)
            .BorderStyle = BorderStyle.FixedSingle
        End With
        With panelTotalHours
            .BackColor = Color.FromArgb(30, 30, 30)
            .Size = New Size(formWidth \ 2 - 20, formHeight \ 2 - 20)
            .Location = New Point(formWidth \ 2 + 10, formHeight \ 2)
            .BorderStyle = BorderStyle.FixedSingle
        End With
        With Label5
            .Text = "Total Hours: 0.00"
            .ForeColor = Color.Yellow
            .BackColor = Color.Transparent
            .AutoSize = True
            .Font = New Font(FontLoader.RobotoFont, 48, FontStyle.Italic Or FontStyle.Underline)
        End With

        ApplyLabelStyles()
        AdjustLabelFontSizes()
        CenterLabel5InPanel()

        updateTimer = New System.Timers.Timer(1000)
        AddHandler updateTimer.Elapsed, AddressOf UpdateTimerElapsed
        updateTimer.Start()

        StartCountdownTimer()

        resizeTimer.Interval = 250
        AddHandler resizeTimer.Tick, AddressOf ResizeTimer_Tick

        SetupScheduleFileWatcher()

        cancellationTokenSource = New CancellationTokenSource()
        monitorThread = New Thread(AddressOf MonitorExecuteFile) With {.IsBackground = True}
        monitorThread.Start()

        panelCycleInfo.Controls.Add(Label1)
        panelCycleInfo.Controls.Add(Label2)
        panelTotalHours.Controls.Add(Label5)

        Label1.Dock = DockStyle.None
        Label2.Dock = DockStyle.None
        Label5.Dock = DockStyle.None
        Label1.BringToFront()
        Label2.BringToFront()
        Label5.BringToFront()

        timer1.Interval = 59000
        timer1.Start()
    End Sub

    '=== Idle tick ===
    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles timer1.Tick
        IdlePrevention.NoSleepTil()
    End Sub

    '=== Label styling (kept) ===
    Private Sub ApplyLabelStyles()
        Label1.Font = New Font(FontLoader.RobotoFont, 45, FontStyle.Bold Or FontStyle.Underline)
        Label2.Font = New Font(FontLoader.RobotoFont, 45, FontStyle.Bold)
        Label2.ForeColor = Color.Yellow
        Label1.ForeColor = Color.Gold
        Label1.BackColor = Color.Transparent
        Label2.BackColor = Color.Transparent
        Label5.Font = New Font(FontLoader.RobotoFont, 70, FontStyle.Italic Or FontStyle.Underline)
        Label5.ForeColor = Color.Orange
        Label5.BackColor = Color.Transparent
    End Sub
    Private Sub CenterLabel5InPanel()
        If panelTotalHours IsNot Nothing AndAlso Label5 IsNot Nothing Then
            Label5.Location = New Point(
                (panelTotalHours.Width - Label5.Width) \ 2,
                (panelTotalHours.Height - Label5.Height) \ 2
            )
        End If
    End Sub
    Private Sub CenterLabel2InPanel()
        If panelCycleInfo IsNot Nothing AndAlso Label2 IsNot Nothing Then
            Label2.Location = New Point(
                (panelCycleInfo.Width - Label2.Width) \ 2,
                (panelCycleInfo.Height - Label2.Height) \ 2
            )
        End If
    End Sub
    Private Sub PositionLabel1AtBottom()
        If panelCycleInfo Is Nothing OrElse Label1 Is Nothing OrElse Label2 Is Nothing Then Return
        Dim paddingBetween As Integer = 10
        Dim newTop As Integer = Label2.Bottom + paddingBetween
        If newTop + Label1.Height > panelCycleInfo.Height Then
            newTop = panelCycleInfo.Height - Label1.Height - 10
        End If
        Label1.Location = New Point((panelCycleInfo.Width - Label1.Width) \ 2, newTop)
    End Sub

    '=== Resize plumbing (kept) ===
    Private Sub AndonWatcher_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        If Not Me.Created Then Exit Sub
        Dim formWidth As Integer = Me.ClientSize.Width
        Dim formHeight As Integer = Me.ClientSize.Height
        panelCycleInfo.Size = New Size(formWidth \ 2 - 20, formHeight \ 2 - 20)
        panelCycleInfo.Location = New Point(10, formHeight \ 2)
        panelTotalHours.Size = New Size(formWidth \ 2 - 20, formHeight \ 2 - 20)
        panelTotalHours.Location = New Point(formWidth \ 2 + 10, formHeight \ 2)
        AdjustLabelFontSizes()
    End Sub
    Private Sub AndonWatcher_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        AdjustFontSize()
        ResizeColumnsSmart()
    End Sub
    Private Sub AndonWatcher_SizeChanged(sender As Object, e As EventArgs) Handles Me.SizeChanged
        resizeTimer.Stop()
        resizeTimer.Start()
    End Sub
    Private Sub ResizeTimer_Tick(sender As Object, e As EventArgs)
        If DateTime.Now.Subtract(lastResizeTime).TotalMilliseconds < 200 Then Exit Sub
        lastResizeTime = DateTime.Now
        resizeTimer.Stop()
        If Me.WindowState = FormWindowState.Normal Then
            Me.Size = New Size(1400, 800)
        End If
        AdjustFontSize()
        AdjustLabelFontSizes()
        ResizeColumnsSmart()
    End Sub
    Private Sub AdjustFontSize()
        If DataGridView1.Columns.Count = 0 OrElse DataGridView1.Rows.Count = 0 Then Exit Sub
        Dim newFontSize As Single = If(Me.WindowState = FormWindowState.Maximized, 45, 30)
        DataGridView1.DefaultCellStyle.Font = New Font(FontLoader.RobotoFont, newFontSize, FontStyle.Regular)
        DataGridView1.ColumnHeadersDefaultCellStyle.Font = New Font(FontLoader.RobotoFont, newFontSize + 1, FontStyle.Bold)
        DataGridView1.RowTemplate.Height = CInt(newFontSize * 1.75)
        DataGridView1.DefaultCellStyle.Padding = New Padding(5)
        For Each row As DataGridViewRow In DataGridView1.Rows
            If row Is Nothing OrElse row.IsNewRow Then Continue For
            Try : row.Height = DataGridView1.RowTemplate.Height : Catch : End Try
        Next
        ResizeColumnsSmart()
    End Sub
    Private Sub AdjustLabelFontSizes()
        If Me.InvokeRequired Then
            Me.Invoke(New MethodInvoker(AddressOf AdjustLabelFontSizes))
            Return
        End If
        If panelCycleInfo Is Nothing OrElse Label1 Is Nothing OrElse Label2 Is Nothing Then Return

        Dim maxWidth = panelCycleInfo.ClientSize.Width - 20
        Dim maxHeight = panelCycleInfo.ClientSize.Height - 20

        Dim label2FontSize As Single = If(Me.WindowState = FormWindowState.Maximized, 150, 75)
        Dim label1FontSize As Single = If(Me.WindowState = FormWindowState.Maximized, 68, 55)

        Label2.Font = New Font(FontLoader.RobotoFont, label2FontSize, FontStyle.Bold)
        Label1.Font = New Font(FontLoader.RobotoFont, label1FontSize, FontStyle.Bold Or FontStyle.Underline)
        Label2.AutoSize = True : Label1.AutoSize = True

        While (Label2.Width > maxWidth Or Label2.Height > maxHeight * 0.6) And label2FontSize > 10
            label2FontSize -= 2
            Label2.Font = New Font(FontLoader.RobotoFont, label2FontSize, FontStyle.Bold)
        End While
        While (Label1.Width > maxWidth Or Label1.Height > maxHeight * 0.3) And label1FontSize > 8
            label1FontSize -= 1
            Label1.Font = New Font(FontLoader.RobotoFont, label1FontSize, FontStyle.Bold Or FontStyle.Underline)
        End While

        Dim label1BottomPadding As Integer = 10
        Label1.Location = New Point((panelCycleInfo.ClientSize.Width - Label1.Width) \ 2,
                                    panelCycleInfo.ClientSize.Height - Label1.Height - label1BottomPadding)
        Dim paddingBetweenLabels As Integer = 10
        Label2.Location = New Point((panelCycleInfo.ClientSize.Width - Label2.Width) \ 2,
                                    Label1.Top - Label2.Height - paddingBetweenLabels)
        Label1.BackColor = Color.Transparent
        Label2.BackColor = Color.Transparent
    End Sub
    Private Sub ResizeColumnsSmart()
        If DataGridView1.Columns.Count = 0 Then Exit Sub
        DataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        For Each col As DataGridViewColumn In DataGridView1.Columns
            Select Case col.HeaderText
                Case "Planner"
                    col.FillWeight = 40
                Case "# Orders Past Due", "Hours Past Due", "# Orders Due Today", "Hours Due Today"
                    col.FillWeight = 15
                Case Else
                    col.FillWeight = 10
            End Select
        Next
        AdjustRowHeightsToHalfWindow()
    End Sub
    Private Sub AdjustRowHeightsToHalfWindow()
        If DataGridView1.Rows.Count = 0 Then Exit Sub
        Dim availableHeight As Integer = Me.ClientSize.Height \ 2
        Dim headerHeight As Integer = DataGridView1.ColumnHeadersHeight
        Dim rowCount As Integer = DataGridView1.Rows.Count
        If rowCount > 0 Then
            Dim targetRowHeight As Integer = (availableHeight - headerHeight) \ rowCount
            DataGridView1.RowTemplate.Height = targetRowHeight
            For Each row As DataGridViewRow In DataGridView1.Rows
                row.Height = targetRowHeight
            Next
        End If
    End Sub

    '=== Timers ===
    Private Sub StartCountdownTimer()
        If countdownTimer Is Nothing Then
            countdownTimer = New System.Timers.Timer(1000)
            AddHandler countdownTimer.Elapsed, AddressOf UpdateTimeRemainingLabel
            countdownTimer.Start()
        End If
    End Sub
    Private Sub UpdateTimerElapsed(sender As Object, e As Timers.ElapsedEventArgs)
        If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return
        UpdateTimeRemainingLabel()
    End Sub

    '=== Cycle/labels ===
    Private Sub UpdateCycleInfo(currentCycle As String, timeRemaining As TimeSpan)
        If Me Is Nothing OrElse Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return
        If Me.InvokeRequired Then
            Me.Invoke(Sub() UpdateCycleInfo(currentCycle, timeRemaining)) : Return
        End If
        Label1.Text = currentCycle
        Label2.Text = $": {timeRemaining:mm\:ss}"
        AdjustLabelFontSizes()
    End Sub

    Private Sub UpdateTimeRemainingLabel()
        If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return
        If allSchedules Is Nothing OrElse allSchedules.Count = 0 Then Exit Sub

        Dim result = GetCurrentCycleAndTimeRemaining()
        Dim labelText As String = result.currentItem
        Dim remaining As TimeSpan = result.timeRemaining

        Try
            Me.Invoke(Sub()
                          If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return
                          Label1.Text = labelText
                          Label2.Text = If(labelText = "Outside of Schedule", "", remaining.ToString("hh\:mm\:ss"))
                          AdjustLabelFontSizes()
                          PositionLabel1AtBottom()
                          CenterLabel2InPanel()
                      End Sub)
        Catch ex As ObjectDisposedException
        End Try
    End Sub

    '=== FabAndon.txt reading (kept) ===
    Private Sub ExecuteQuery()
        Try
            If Me.IsHandleCreated Then
                Me.BeginInvoke(Sub() DisplayData())
            End If
        Catch ex As Exception
            Console.WriteLine("ExecuteQuery error: " & ex.Message)
        End Try
    End Sub
    Private Sub DisplayData()
        If Not Me.IsHandleCreated OrElse Not DataGridView1.IsHandleCreated Then Return
        Dim totalHours As Double = 0.0
        Dim fileToRead As String = FilePath

        Try
            Using fs = File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
            End Using
        Catch ex As IOException
            Console.WriteLine("Network FabAndon.txt not accessible, using local copy.")
            fileToRead = LocalFilePath
        End Try

        Try
            SuspendDrawing(DataGridView1)
            displayDataTable.Rows.Clear()

            Using reader As New StreamReader(fileToRead)
                While Not reader.EndOfStream
                    Dim line = reader.ReadLine()
                    Dim data = line.Split(","c)
                    If data.Length = 5 AndAlso data(0) <> "TotalHours" Then
                        Dim machine = data(0).Trim()
                        Dim ordersPastDue As Integer
                        Dim hoursPastDue As Double
                        Dim ordersDueToday As Integer
                        Dim hoursDueToday As Double

                        If Integer.TryParse(data(1), ordersPastDue) AndAlso
                           Double.TryParse(data(2), NumberStyles.Any, CultureInfo.InvariantCulture, hoursPastDue) AndAlso
                           Integer.TryParse(data(3), ordersDueToday) AndAlso
                           Double.TryParse(data(4), NumberStyles.Any, CultureInfo.InvariantCulture, hoursDueToday) Then

                            displayDataTable.Rows.Add(machine, ordersPastDue, hoursPastDue, ordersDueToday, hoursDueToday)
                            totalHours += hoursPastDue + hoursDueToday
                        End If
                    End If
                End While
            End Using

            UpdateTotalHoursLabel(totalHours)
        Catch ex As Exception
            Console.WriteLine("DisplayData fallback error: " & ex.Message)
        Finally
            ResumeDrawing(DataGridView1)
        End Try
    End Sub

    '=== Drawing utils (kept) ===
    <DllImport("user32.dll")>
    Private Shared Function SendMessage(hWnd As IntPtr, wMsg As Integer, wParam As Boolean, lParam As Integer) As Integer
    End Function
    Private Const WM_SETREDRAW As Integer = &HB
    Private Sub SuspendDrawing(control As Control)
        SendMessage(control.Handle, WM_SETREDRAW, False, 0)
    End Sub
    Private Sub ResumeDrawing(control As Control)
        SendMessage(control.Handle, WM_SETREDRAW, True, 0)
        control.Refresh()
    End Sub
    Private Sub UpdateTotalHoursLabel(totalHours As Double)
        Label5.Text = $"Total Hours: {totalHours:F2}"
        CenterLabel5InPanel()
    End Sub

    '=== Grid setup + formatting (kept, with your red highlight) ===
    Private Sub SetupDataGridView()
        displayDataTable.Columns.Add("Planner", GetType(String))
        displayDataTable.Columns.Add("# Orders Past Due", GetType(Integer))
        displayDataTable.Columns.Add("Hours Past Due", GetType(Double))
        displayDataTable.Columns.Add("# Orders Due Today", GetType(Integer))
        displayDataTable.Columns.Add("Hours Due Today", GetType(Double))

        bindingSource.DataSource = displayDataTable
        DataGridView1.DataSource = bindingSource

        With DataGridView1
            .AllowUserToAddRows = False
            .AllowUserToDeleteRows = False
            .ReadOnly = True
            .Dock = DockStyle.Fill
            .BackgroundColor = Color.Black
            .DefaultCellStyle.BackColor = Color.Black
            .DefaultCellStyle.ForeColor = Color.White
            .DefaultCellStyle.Font = New Font(FontLoader.RobotoFont, 24, FontStyle.Regular)
            .ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(50, 50, 50)
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(240, 240, 240)
            .ColumnHeadersDefaultCellStyle.Font = New Font(FontLoader.RobotoFont, 26, FontStyle.Bold)
            .ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            .EnableHeadersVisualStyles = False
        End With

        EnableDoubleBuffering(DataGridView1)
        AddHandler DataGridView1.CellFormatting, AddressOf DataGridView1_CellFormatting
    End Sub
    Private Sub EnableDoubleBuffering(dgv As DataGridView)
        Dim prop = dgv.GetType().GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
        If prop IsNot Nothing Then prop.SetValue(dgv, True, Nothing)
    End Sub
    Private Sub DataGridView1_DataError(sender As Object, e As DataGridViewDataErrorEventArgs) Handles DataGridView1.DataError
        e.Cancel = True
        Console.WriteLine("DataError: " & e.Exception.Message)
    End Sub
    Private Sub DataGridView1_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs) Handles DataGridView1.CellFormatting
        Try
            If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Exit Sub
            If DataGridView1.Columns.Count <= e.ColumnIndex Then Exit Sub
            Dim col = DataGridView1.Columns(e.ColumnIndex)
            If col Is Nothing OrElse String.IsNullOrEmpty(col.HeaderText) Then Exit Sub
            Dim val = e.Value
            If val Is Nothing OrElse IsDBNull(val) Then Exit Sub

            If col.HeaderText = "# Orders Past Due" OrElse col.HeaderText = "Hours Past Due" Then
                Dim valDouble As Double
                If Double.TryParse(val.ToString(), valDouble) AndAlso valDouble <> 0 Then
                    e.CellStyle.BackColor = Color.Red
                    e.CellStyle.ForeColor = Color.White
                Else
                    e.CellStyle.BackColor = DataGridView1.DefaultCellStyle.BackColor
                    e.CellStyle.ForeColor = DataGridView1.DefaultCellStyle.ForeColor
                End If
            End If
        Catch ex As Exception
            Console.WriteLine("CellFormatting exception: " & ex.Message)
        End Try
    End Sub

    '=== FabAndon watcher (kept) ===
    Private Sub StartFileWatcher()
        Dim watcher As New FileSystemWatcher() With {
            .Path = Path.GetDirectoryName(FilePath),
            .Filter = Path.GetFileName(FilePath),
            .EnableRaisingEvents = True
        }
        AddHandler watcher.Changed, AddressOf FileChanged
    End Sub
    Private Sub FileChanged(sender As Object, e As FileSystemEventArgs)
        Try
            File.Copy(FilePath, LocalFilePath, True)
        Catch ex As Exception
            Console.WriteLine("Failed to copy FabAndon.txt to local: " & ex.Message)
        End Try
        If Me.IsHandleCreated Then
            Me.BeginInvoke(Sub() DisplayData())
        End If
    End Sub

    '=== Schedule file watcher (updated to use last-read stamp) ===
    Private Sub SetupScheduleFileWatcher()
        If Not File.Exists(ScheduleFilePath) Then Return
        scheduleFileWatcher = New FileSystemWatcher() With {
            .Path = Path.GetDirectoryName(ScheduleFilePath),
            .Filter = Path.GetFileName(ScheduleFilePath),
            .NotifyFilter = NotifyFilters.LastWrite Or NotifyFilters.Size Or NotifyFilters.FileName,
            .EnableRaisingEvents = True
        }
        AddHandler scheduleFileWatcher.Changed, AddressOf ScheduleFileChanged
        AddHandler scheduleFileWatcher.Created, AddressOf ScheduleFileChanged
        AddHandler scheduleFileWatcher.Renamed, AddressOf ScheduleFileChanged
    End Sub
    Private Sub ScheduleFileChanged(sender As Object, e As FileSystemEventArgs)
        Try
            SyncLock scheduleFileLock
                Dim lastWrite = File.GetLastWriteTime(ScheduleFilePath)
                If lastWrite <= scheduleFileLastReadTime Then Return
                Dim updatedSchedules = ReadScheduleFromFile(ScheduleFilePath)
                If updatedSchedules IsNot Nothing AndAlso updatedSchedules.Count > 0 Then
                    allSchedules = updatedSchedules
                    scheduleFileLastReadTime = lastWrite
                    UpdateCycleInfoUI()
                End If
            End SyncLock
        Catch ex As Exception
            Console.WriteLine("Error reloading schedule file: " & ex.Message)
        End Try
    End Sub
    Private Sub UpdateCycleInfoUI()
        Dim cycleInfo = GetCurrentCycleAndTimeRemaining()
        UpdateCycleInfo(cycleInfo.currentItem, cycleInfo.timeRemaining)
    End Sub

    '=== Monitor ejectbutton (kept) ===
    Private Sub MonitorExecuteFile()
        Dim commandFilePath As String = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ejectbutton.txt")
        While Not cancellationTokenSource.Token.IsCancellationRequested
            Try
                If File.Exists(commandFilePath) Then
                    Dim lines = File.ReadAllLines(commandFilePath)
                    For Each line In lines
                        Dim trimmedLine = line.Trim().ToLowerInvariant()
                        If trimmedLine = "execute order 66 = yes" Then
                            If Me.IsHandleCreated Then
                                Try : Me.Invoke(Sub() Me.Close()) : Catch ex As ObjectDisposedException : End Try
                            End If
                            Exit While
                        End If
                    Next
                End If
            Catch ex As Exception
                Console.WriteLine("Error reading ejectbutton.txt: " & ex.Message)
            End Try
            Thread.Sleep(1000)
        End While
    End Sub

    '=== Close cleanup (kept) ===
    Private Sub AndonWatcher_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        Try
            cancellationTokenSource?.Cancel()
            monitorThread?.Join(2000)
            updateTimer?.Stop() : updateTimer?.Dispose()
            countdownTimer?.Stop() : countdownTimer?.Dispose()
            formatTimer?.Stop() : formatTimer?.Dispose()
            resizeTimer?.Stop() : resizeTimer?.Dispose()
            If scheduleFileWatcher IsNot Nothing Then
                scheduleFileWatcher.EnableRaisingEvents = False
                RemoveHandler scheduleFileWatcher.Changed, AddressOf ScheduleFileChanged
                RemoveHandler scheduleFileWatcher.Created, AddressOf ScheduleFileChanged
                RemoveHandler scheduleFileWatcher.Renamed, AddressOf ScheduleFileChanged
                scheduleFileWatcher.Dispose()
            End If
        Catch ex As Exception
            Console.WriteLine("FormClosing error: " & ex.Message)
        End Try
        If cancellationTokenSource IsNot Nothing Then cancellationTokenSource.Cancel()
    End Sub
    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If updateTimer IsNot Nothing Then updateTimer.Stop() : updateTimer.Dispose() : updateTimer = Nothing
        If countdownTimer IsNot Nothing Then countdownTimer.Stop() : countdownTimer.Dispose() : countdownTimer = Nothing
        MyBase.OnFormClosing(e)
    End Sub

    '=== PARSING: robust dates/times + tolerant keys ===
    Private Shared ReadOnly DateFormats As String() = {
        "yyyy-MM-dd", "M/d/yyyy", "MM/dd/yyyy", "yyyy/M/d"
    }
    Private Shared ReadOnly TimeFormats As String() = {
        "h:mm tt", "hh:mm tt", "h:mmtt", "hh:mmtt", "H:mm", "HH:mm"
    }
    Private Function ParseDateStrict(s As String, ByRef result As Date) As Boolean
        Return Date.TryParseExact(s.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, result)
    End Function
    Private Function ParseTimeStrict(s As String, ByRef result As TimeSpan) As Boolean
        Dim norm = System.Text.RegularExpressions.Regex.Replace(s.Trim(), "(?i)\s*(AM|PM)$", " $1")
        Dim dt As Date
        If Date.TryParseExact(norm, TimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, dt) Then
            result = dt.TimeOfDay
            Return True
        End If
        Return False
    End Function

    Private Function ReadScheduleFromFile(filePath As String) As List(Of DailySchedule)
        If Not File.Exists(filePath) Then Return New List(Of DailySchedule)
        Dim lines = File.ReadAllLines(filePath)
        Dim schedules As New List(Of DailySchedule)
        Dim currentSchedule As DailySchedule = Nothing
        Dim parsingItems As Boolean = False

        For Each raw In lines
            Dim line = raw.Trim()
            If String.IsNullOrWhiteSpace(line) Then Continue For

            ' Split tolerant "Key : Value" vs "Key: Value"
            Dim key As String = Nothing, val As String = Nothing
            Dim colonIdx = line.IndexOf(":"c)
            If colonIdx > 0 Then
                key = line.Substring(0, colonIdx).Trim()
                val = line.Substring(colonIdx + 1).Trim()
            End If

            If key IsNot Nothing AndAlso key.Equals("EffectiveDate", StringComparison.OrdinalIgnoreCase) Then
                If currentSchedule IsNot Nothing Then schedules.Add(currentSchedule)
                currentSchedule = New DailySchedule() With {.Items = New List(Of ScheduleItem)()}
                Dim d As Date
                If Not ParseDateStrict(val, d) Then Throw New FormatException($"Invalid EffectiveDate: '{val}'")
                currentSchedule.EffectiveDate = d.Date
                parsingItems = False

            ElseIf key IsNot Nothing AndAlso key.Equals("Schedule Name", StringComparison.OrdinalIgnoreCase) Then
                If currentSchedule Is Nothing Then currentSchedule = New DailySchedule() With {.Items = New List(Of ScheduleItem)(), .EffectiveDate = Date.Today}
                currentSchedule.ScheduleName = val

            ElseIf key IsNot Nothing AndAlso key.Equals("Shift Name", StringComparison.OrdinalIgnoreCase) Then
                If currentSchedule Is Nothing Then currentSchedule = New DailySchedule() With {.Items = New List(Of ScheduleItem)(), .EffectiveDate = Date.Today}
                currentSchedule.ShiftName = val

            ElseIf key IsNot Nothing AndAlso key.Equals("Shift Start", StringComparison.OrdinalIgnoreCase) Then
                If currentSchedule IsNot Nothing Then
                    Dim ts As TimeSpan
                    If Not ParseTimeStrict(val, ts) Then Throw New FormatException($"Invalid Shift Start: '{val}'")
                    currentSchedule.ShiftStart = ts
                End If

            ElseIf key IsNot Nothing AndAlso key.Equals("Shift End", StringComparison.OrdinalIgnoreCase) Then
                If currentSchedule IsNot Nothing Then
                    Dim ts As TimeSpan
                    If Not ParseTimeStrict(val, ts) Then Throw New FormatException($"Invalid Shift End: '{val}'")
                    currentSchedule.ShiftEnd = ts
                End If

            ElseIf line.StartsWith("Activities", StringComparison.OrdinalIgnoreCase) Then
                parsingItems = True

            ElseIf parsingItems AndAlso currentSchedule IsNot Nothing AndAlso line.Contains(","c) Then
                Dim parts = line.Split(","c)
                If parts.Length >= 3 Then
                    Dim name = parts(0).Trim()
                    Dim startTs As TimeSpan, endTs As TimeSpan
                    If Not ParseTimeStrict(parts(1), startTs) Then Throw New FormatException($"Invalid activity start time: '{parts(1)}'")
                    If Not ParseTimeStrict(parts(2), endTs) Then Throw New FormatException($"Invalid activity end time: '{parts(2)}'")
                    currentSchedule.Items.Add(New ScheduleItem With {.Name = name, .StartTime = startTs, .EndTime = endTs})
                End If
            End If
        Next

        If currentSchedule IsNot Nothing Then schedules.Add(currentSchedule)

        ' Sort for predictable selection
        Return schedules.OrderBy(Function(s) s.EffectiveDate).ThenBy(Function(s) s.ShiftName).ToList()
    End Function

    '=== Selection helpers (fixed) ===
    Private Function GetScheduleForToday(schedules As List(Of DailySchedule), Optional targetDate As Date = Nothing) As DailySchedule
        If targetDate = Date.MinValue Then targetDate = Date.Today
        Return schedules.Where(Function(s) s.EffectiveDate <= targetDate).
                         OrderByDescending(Function(s) s.EffectiveDate).
                         FirstOrDefault()
    End Function

    Private Function GetCurrentSchedule(schedules As List(Of DailySchedule)) As DailySchedule
        Dim now = DateTime.Now
        Dim today = now.Date
        Dim currentTime = now.TimeOfDay

        Dim mostRecent = schedules.Where(Function(s) s.EffectiveDate <= today).
                                   OrderByDescending(Function(s) s.EffectiveDate).
                                   FirstOrDefault()
        If mostRecent Is Nothing Then Return Nothing

        Dim start = mostRecent.ShiftStart
        Dim [end] = mostRecent.ShiftEnd

        If start <= [end] Then
            If currentTime >= start AndAlso currentTime < [end] Then Return mostRecent
        Else
            If currentTime >= start OrElse currentTime < [end] Then Return mostRecent
        End If

        Return mostRecent
    End Function
    Private Function GetScheduleByShift(schedules As List(Of DailySchedule), shiftName As String, targetDate As Date) As DailySchedule
        Return schedules.
            Where(Function(s) s.ShiftName IsNot Nothing AndAlso
                              s.ShiftName.Equals(shiftName, StringComparison.OrdinalIgnoreCase) AndAlso
                              s.EffectiveDate <= targetDate).
            OrderByDescending(Function(s) s.EffectiveDate).
            FirstOrDefault()
    End Function

    '=== Core: current item + time remaining (anchored overnight) ===
    Private Function GetCurrentCycleAndTimeRemaining() As (currentItem As String, timeRemaining As TimeSpan)
        If allSchedules Is Nothing OrElse allSchedules.Count = 0 Then
            Return (String.Empty, TimeSpan.Zero)
        End If

        Dim now = DateTime.Now
        Dim today = now.Date

        Dim applicableSchedule = GetCurrentSchedule(allSchedules)
        If applicableSchedule Is Nothing Then
            Return (String.Empty, TimeSpan.Zero)
        End If

        Dim start = applicableSchedule.ShiftStart
        Dim [end] = applicableSchedule.ShiftEnd
        Dim overnight = ([end] <= start)

        ' If overnight and we are after midnight but before shift end, the base is yesterday
        Dim baseDate As Date = today
        If overnight AndAlso now.TimeOfDay < [end] Then
            baseDate = today.AddDays(-1)
        End If

        Dim shiftStartDt = baseDate.Add(start)
        Dim shiftEndDt = If(overnight, baseDate.AddDays(1).Add([end]), baseDate.Add([end]))

        If now < shiftStartDt OrElse now >= shiftEndDt Then
            Return ("Outside of Schedule", TimeSpan.Zero)
        End If

        For Each item In applicableSchedule.Items
            Dim itemStart = baseDate.Add(item.StartTime)
            Dim itemEnd = baseDate.Add(item.EndTime)
            If itemEnd <= itemStart Then itemEnd = itemEnd.AddDays(1)
            If now >= itemStart AndAlso now < itemEnd Then
                Return (item.Name, itemEnd - now)
            End If
        Next

        Return ("Shift In Progress", shiftEndDt - now)
    End Function

    '=== Misc (kept) ===
    Private Sub CheckLabelFont()
        If Label1 Is Nothing Then Return
        Dim fontInfo As String = $"Label1 Font: {Label1.Font.Name}, Size: {Label1.Font.Size}, Style: {Label1.Font.Style}"
        MessageBox.Show(fontInfo, "Font Check")
    End Sub

End Class
