<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class AndonWatcher
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        If disposing AndAlso components IsNot Nothing Then
            components.Dispose()
        End If

        ' Stop timers only if they are not null
        If updateTimer IsNot Nothing Then
            updateTimer.Stop()
        End If
        If flashTimer IsNot Nothing Then
            flashTimer.Stop()
        End If

        MyBase.Dispose(disposing)
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.DataGridView1 = New System.Windows.Forms.DataGridView()
        Me.Label5 = New System.Windows.Forms.Label()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.panelTotalHours = New System.Windows.Forms.Panel()
        Me.panelCycleInfo = New System.Windows.Forms.Panel()
        CType(Me.DataGridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.panelTotalHours.SuspendLayout()
        Me.panelCycleInfo.SuspendLayout()
        Me.SuspendLayout()
        '
        'DataGridView1
        '
        Me.DataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.DataGridView1.Location = New System.Drawing.Point(12, 12)
        Me.DataGridView1.Name = "DataGridView1"
        Me.DataGridView1.RowHeadersVisible = False
        Me.DataGridView1.Size = New System.Drawing.Size(776, 314)
        Me.DataGridView1.TabIndex = 0
        '
        'Label5
        '
        Me.Label5.Anchor = System.Windows.Forms.AnchorStyles.None
        Me.Label5.Font = New System.Drawing.Font("Microsoft Sans Serif", 34.75!, CType((System.Drawing.FontStyle.Italic Or System.Drawing.FontStyle.Underline), System.Drawing.FontStyle), System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label5.ForeColor = System.Drawing.Color.PaleTurquoise
        Me.Label5.Location = New System.Drawing.Point(3, 45)
        Me.Label5.Name = "Label5"
        Me.Label5.Size = New System.Drawing.Size(277, 54)
        Me.Label5.TabIndex = 3
        Me.Label5.Text = "Total Hours "
        '
        'Label1
        '
        Me.Label1.Anchor = System.Windows.Forms.AnchorStyles.None
        Me.Label1.BackColor = System.Drawing.SystemColors.ActiveCaptionText
        Me.Label1.Font = New System.Drawing.Font("Microsoft Sans Serif", 30.0!, System.Drawing.FontStyle.Underline, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label1.ForeColor = System.Drawing.Color.Gold
        Me.Label1.Location = New System.Drawing.Point(3, 185)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(200, 100)
        Me.Label1.TabIndex = 1
        Me.Label1.Text = "Cycle"
        Me.Label1.TextAlign = System.Drawing.ContentAlignment.BottomCenter
        '
        'Label2
        '
        Me.Label2.Anchor = System.Windows.Forms.AnchorStyles.None
        Me.Label2.BackColor = System.Drawing.SystemColors.ActiveCaptionText
        Me.Label2.Font = New System.Drawing.Font("Microsoft Sans Serif", 32.25!, System.Drawing.FontStyle.Underline, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label2.ForeColor = System.Drawing.Color.Yellow
        Me.Label2.Location = New System.Drawing.Point(68, 48)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(400, 125)
        Me.Label2.TabIndex = 2
        Me.Label2.Text = "Time Left"
        Me.Label2.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        '
        'panelTotalHours
        '
        Me.panelTotalHours.Controls.Add(Me.Label5)
        Me.panelTotalHours.Location = New System.Drawing.Point(405, 348)
        Me.panelTotalHours.Name = "panelTotalHours"
        Me.panelTotalHours.Size = New System.Drawing.Size(383, 100)
        Me.panelTotalHours.TabIndex = 4
        '
        'panelCycleInfo
        '
        Me.panelCycleInfo.Controls.Add(Me.Label2)
        Me.panelCycleInfo.Controls.Add(Me.Label1)
        Me.panelCycleInfo.Location = New System.Drawing.Point(12, 348)
        Me.panelCycleInfo.Name = "panelCycleInfo"
        Me.panelCycleInfo.Size = New System.Drawing.Size(387, 292)
        Me.panelCycleInfo.TabIndex = 5
        '
        'AndonWatcher
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.SystemColors.ActiveCaptionText
        Me.ClientSize = New System.Drawing.Size(800, 652)
        Me.Controls.Add(Me.panelCycleInfo)
        Me.Controls.Add(Me.panelTotalHours)
        Me.Controls.Add(Me.DataGridView1)
        Me.ForeColor = System.Drawing.Color.Transparent
        Me.Name = "AndonWatcher"
        Me.Text = "Andon Watcher"
        CType(Me.DataGridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.panelTotalHours.ResumeLayout(False)
        Me.panelCycleInfo.ResumeLayout(False)
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents DataGridView1 As DataGridView
    Friend WithEvents Label5 As Label
    Friend WithEvents Label1 As Label
    Friend WithEvents Label2 As Label
    Friend WithEvents panelTotalHours As Panel
    Friend WithEvents panelCycleInfo As Panel
End Class
