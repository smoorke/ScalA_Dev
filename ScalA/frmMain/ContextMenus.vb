Imports System.Collections.Concurrent
Imports System.Runtime.InteropServices
Imports System.Threading
Imports Microsoft.VisualBasic.FileIO

Public NotInheritable Class ContextMenus
    'dummy class to prevent form being generated
End Class
Partial Public NotInheritable Class FrmMain

#Region "cmsQuit"
    Private Sub CloseScalAToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles CloseScalAToolStripMenuItem.Click
        btnQuit.PerformClick()
    End Sub

    Private Sub CloseAstoniaToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles CloseAstoniaToolStripMenuItem.Click
        AltPP?.CloseOrKill()
    End Sub

    Private Async Sub CloseBothToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles CloseBothToolStripMenuItem.Click
        AltPP?.CloseOrKill()
        Await Task.Run(action:=Async Sub()
                                   While Not AltPP?.HasExited()
                                       Await Task.Delay(50)
                                   End While
                               End Sub)
        btnQuit.PerformClick()
    End Sub

    Private Async Sub CloseAllToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles CloseAllToolStripMenuItem.Click
        tmrOverview.Stop()
        tmrTick.Stop()
        tmrActive.Stop()
        WindowState = FormWindowState.Minimized
        Dim procs = AstoniaProcess.EnumAll().ToList
        Parallel.ForEach(procs, Sub(ap) ap.CloseOrKill())

        Dim cts As New Threading.CancellationTokenSource()
        cts.CancelAfter(100 * procs.Count)
        Dim ct = cts.Token
        Await Task.Run(action:=Async Sub()
                                   While Not ct.IsCancellationRequested AndAlso
                                         procs.Any(Function(ap As AstoniaProcess) Not ap.HasExited)
                                       CloseErrorDialog()
                                       Await Task.Delay(34)
                                       dBug.Print("busy error dialog closer")
                                   End While
                               End Sub, ct)
        btnQuit.PerformClick()
    End Sub

    Private Sub CloseAllExceptToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles CloseAllExceptToolStripMenuItem.Click
        Parallel.ForEach(AstoniaProcess.ListProcesses(blackList, False).Where(Function(ap) ap.Id <> AltPP.Id), Sub(pp As AstoniaProcess)
                                                                                                                   pp.CloseOrKill()
                                                                                                               End Sub)
        AppActivate(scalaPID)
    End Sub

    Private Sub CloseAllButNameToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles CloseAllButNameToolStripMenuItem.Click
        Parallel.ForEach(AstoniaProcess.ListProcesses(blackList, False).Where(Function(ap) ap.Id <> sender.Tag.Id), Sub(pp As AstoniaProcess)
                                                                                                                        pp.CloseOrKill()
                                                                                                                    End Sub)
        AppActivate(scalaPID)
    End Sub

    Private Sub CloseAllOverviewToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles CloseAllOverviewToolStripMenuItem.Click
        Dim procs = pnlOverview.Controls().OfType(Of AButton).Select(Of AstoniaProcess)(Function(ab) ab.AP)
        Parallel.ForEach(procs, Sub(ap) ap?.CloseOrKill())
        AppActivate(scalaPID)
    End Sub

    Private Sub cmsQuit_Opening(sender As ContextMenuStrip, e As System.ComponentModel.CancelEventArgs) Handles cmsQuit.Opening
        sender.Opacity = 0
        If cboAlt.SelectedIndex = 0 Then
            CloseAstoniaToolStripMenuItem.Visible = False
            CloseBothToolStripMenuItem.Visible = False
            CloseAllOverviewToolStripMenuItem.Visible = pnlOverview.Controls.OfType(Of AButton).Any(Function(ab) ab.AP IsNot Nothing)
            CloseAllExceptToolStripMenuItem.Visible = False
        Else
            CloseAstoniaToolStripMenuItem.Text = $"Close {AltPP.UserName}"
            CloseBothToolStripMenuItem.Text = $"Close {AltPP.UserName} && ScalA"
            CloseAstoniaToolStripMenuItem.Visible = True
            CloseBothToolStripMenuItem.Visible = True
            CloseAllOverviewToolStripMenuItem.Visible = False
            CloseAllExceptToolStripMenuItem.Text = $"Close All but {AltPP.UserName}"
            Task.Run(Sub() Me.BeginInvoke(Sub() CloseAllExceptToolStripMenuItem.Visible = AstoniaProcess.ListProcesses(blackList, True).Any(Function(ap As AstoniaProcess) ap.Id <> AltPP.Id)))
        End If

        Dim dpi As Single = 96.0!
        DpiSafe.GetDpiForMonitorSafe(MonitorFromPoint(MousePosition, 2), 0, dpi, dpi)
        Dim sf As Single = dpi / 96.0!

        sender.ImageScalingSize = New Size(16 * sf, 16 * sf)
        sender.Font = New Font(sender.Font.FontFamily, 12 * sf, FontStyle.Regular, GraphicsUnit.Pixel)
        CloseScalAToolStripMenuItem.Font = New Font(sender.Font, FontStyle.Bold)

        Task.Run(Sub()
                     Dim aps = AstoniaProcess.Enumerate(False).ToList
                     If aps.Count = 0 OrElse (aps.Count = 1 AndAlso DirectCast(Me.Invoke(Function() cboAlt.SelectedIndex > 0), Boolean)) Then
                         Me.BeginInvoke(Sub()
                                            CloseAllSeparator.Visible = False
                                            CloseAllToolStripMenuItem.Visible = False
                                        End Sub)
                     Else
                         Me.BeginInvoke(Sub()
                                            CloseAllSeparator.Visible = True
                                            CloseAllToolStripMenuItem.Visible = True
                                        End Sub)
                     End If
                 End Sub)

        Task.Run(Sub()
                     If AstoniaProcess.EnumSomeone.Any() Then
                         Me.BeginInvoke(Sub() CloseAllIdleToolStripMenuItem.Visible = True)
                     Else
                         Me.BeginInvoke(Sub() CloseAllIdleToolStripMenuItem.Visible = False)
                     End If
                 End Sub)

        ttMain.Hide(btnQuit)
        pbZoom.Visible = False
        AButton.ActiveOverview = False

    End Sub

    Private Sub cmsQuit_Closed(sender As Object, e As ToolStripDropDownClosedEventArgs) Handles cmsQuit.Closed
        Dim unused = RestoreClicking()
    End Sub
#End Region 'cmsQuit

    Private Sub CloseToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles CloseToolStripMenuItem.Click
        'PostMessage(CType(sender.Tag, AstoniaProcess).MainWindowHandle, &H100, Keys.F12, IntPtr.Zero)
        DirectCast(sender.Tag, AstoniaProcess)?.CloseOrKill()
    End Sub

    Private Sub SelectToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles SelectToolStripMenuItem.Click
        Dim pp As AstoniaProcess = DirectCast(sender.Tag, AstoniaProcess)
        If pp Is Nothing Then Exit Sub
        dBug.Print("SelectToolStrip: " & pp.UserName)
        SelectAlt(pp)
    End Sub

    Private Sub ReLaunchToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles ReLaunchToolStripMenuItem.Click
        Dim pp As AstoniaProcess = DirectCast(sender.Tag, AstoniaProcess)
        AltPP = pp
        AltPP.restart()
    End Sub


    Private Sub TopMostToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles TopMostToolStripMenuItem.Click
        Dim pp As AstoniaProcess = DirectCast(sender.Tag, AstoniaProcess)
        If pp Is Nothing Then Exit Sub
        dBug.Print("Topmost " & Not sender.Checked)
        If Not sender.Checked Then
            SetWindowPos(pp.MainWindowHandle, SWP_HWND.TOPMOST, 0, 0, 0, 0, SetWindowPosFlags.IgnoreResize Or SetWindowPosFlags.IgnoreMove)
        Else
            SetWindowPos(pp.MainWindowHandle, SWP_HWND.NOTOPMOST, 0, 0, 0, 0, SetWindowPosFlags.IgnoreResize Or SetWindowPosFlags.IgnoreMove)
        End If
    End Sub
    Private Shared closeAllIdleTSMI As ToolStripMenuItem = Nothing
    Private Sub CmsAlt_Opening(sender As ContextMenuStrip, e As System.ComponentModel.CancelEventArgs) Handles cmsAlt.Opening
        If My.Computer.Keyboard.ShiftKeyDown OrElse My.Computer.Keyboard.CtrlKeyDown Then
            cmsQuickLaunch.Show(sender.SourceControl, sender.SourceControl.PointToClient(MousePosition))
            e.Cancel = True
            Exit Sub
        End If

        If Application.OpenForms().OfType(Of FrmSettings).Any Then
            FrmSettings.BringToFront()
            FrmSettings.btnHelp.Select()
            e.Cancel = True
            Exit Sub
        End If
        'Detach(False)
        UntrapMouse(MouseButtons.Right)
        AppActivate(scalaPID) 'fix right click drag bug

        'Dim dpi As Single = 96.0!
        'DpiSafe.GetDpiForMonitorSafe(MonitorFromPoint(MousePosition, 2), 0, dpi, dpi)
        'Dim sf As Single = dpi / 96.0!

        'sender.ImageScalingSize = New Size(16 * sf, 16 * sf)
        'For Each item As ToolStripMenuItem In sender.Items.OfType(Of ToolStripMenuItem)
        '    item.font = New Font(item.Font.FontFamily, 9 * sf)
        'Next

        Dim dpi As Single = 96.0!
        DpiSafe.GetDpiForMonitorSafe(MonitorFromPoint(MousePosition, 2), 0, dpi, dpi)
        Dim sf As Single = dpi / 96.0!

        sender.ImageScalingSize = New Size(16 * sf, 16 * sf)
        sender.Font = New Font(sender.Font.FontFamily, 12 * sf, FontStyle.Regular, GraphicsUnit.Pixel)
        SelectToolStripMenuItem.Font = New Font(sender.Font, FontStyle.Bold)

        NoneSortToolStripMenuItem.Image = EmptyIcon
        NoOtherScalAsToolStripMenuItem.Image = EmptyIcon
        NoOtherOverviewsToolStripMenuItem.Image = EmptyIcon

        Dim pp As AstoniaProcess = DirectCast(sender.SourceControl, AButton).AP
        sender.Tag = pp

        SelectToolStripMenuItem.Text = "Select " & pp?.UserName
        SelectToolStripMenuItem.Image = pp?.GetIcon?.ToBitmap
        SelectToolStripMenuItem.Tag = pp


        dBug.Print($"cmsAlt {pp?.Name} ""{pp?.loggedInAs}"" {pp?.UserName}")

        If pp?.Name = "Someone" Then
            ReLaunchToolStripMenuItem.Visible = True
            If String.IsNullOrWhiteSpace(pp?.loggedInAs) Then
                ReLaunchToolStripMenuItem.Text = $"ReLaunch {pp.UserName}"
            Else
                ReLaunchToolStripMenuItem.Text = $"ReLaunch {pp?.loggedInAs}"
            End If
        Else
            ReLaunchToolStripMenuItem.Visible = False
        End If
        ReLaunchToolStripMenuItem.Tag = pp

        TopMostToolStripMenuItem.Checked = pp?.TopMost()
        TopMostToolStripMenuItem.Tag = pp

        SortSubToolStripMenuItem.Tag = pp

        MoveToolStripMenuItem.Tag = pp

        ActiveOverviewToolStripMenuItem.Checked = My.Settings.gameOnOverview

        SidebarModeToolStripMenuItem.Checked = SidebarScalA IsNot Nothing

        If sender.Items.Contains(closeAllIdleTSMI) Then
            sender.Items.Remove(closeAllIdleTSMI)
        End If

        sender.Items.RemoveAt(sender.Items.Count - 1)
        sender.Items.Add("Close " & pp?.UserName, My.Resources.F12, AddressOf CloseToolStripMenuItem_Click).Tag = pp

        Dim other As String = If(pp?.Name = "Someone", "Other ", "")
        Dim somecount As Integer = AstoniaProcess.EnumSomeone.Count(Function(p) p.Name = "Someone")
        dBug.Print($"somecount {somecount}")
        If somecount > 0 AndAlso Not (other = "Other " AndAlso somecount = 1) Then
            closeAllIdleTSMI = sender.Items.Add($"Close All {other}Someone", My.Resources.moreF12, AddressOf CloseAllIdle_Click)
            closeAllIdleTSMI.Tag = pp
        End If

        CloseAllButNameToolStripMenuItem.Text = $"Close All but {pp?.UserName}"
        CloseAllButNameToolStripMenuItem.Tag = pp

    End Sub
    Private Sub MoveToolStripMenuItem_DropDownOpening(sender As ToolStripMenuItem, e As EventArgs) Handles MoveToolStripMenuItem.DropDownOpening
        Dim lst = EnumOtherOverviews.OrderBy(Function(p) p.ProcessName, nsSorter).ToList
        MoveToolStripMenuItem.DropDownItems.Clear()
        MoveToolStripMenuItem.DropDownItems.Add(NoOtherOverviewsToolStripMenuItem)
        NoOtherOverviewsToolStripMenuItem.Visible = lst.Count = 0

        MoveToolStripMenuItem.DropDownItems.Add(KeepToolStripMenuItem)
        MoveToolStripMenuItem.DropDownItems.Add(New ToolStripSeparator With {.Visible = lst.Count > 0})
        KeepToolStripMenuItem.Visible = lst.Count > 0
        KeepToolStripMenuItem.CheckState = If(My.Settings.KeepOnOverview, CheckState.Indeterminate, CheckState.Unchecked)

        dBug.Print(sender.Tag.name)
        Dim Rang = lst.Select(Function(p) New ToolStripMenuItem(p.ProcessName, Nothing, AddressOf MoveTo_Click) With {.Tag = New Tuple(Of AstoniaProcess, Process)(sender.Tag, p)}).ToArray
        MoveToolStripMenuItem.DropDownItems.AddRange(Rang)
    End Sub

    Private Sub KeepToolStripMenuItem_Mousedown(sender As ToolStripMenuItem, e As MouseEventArgs) Handles KeepToolStripMenuItem.MouseDown
        dBug.Print($"{sender.Owner}")
        CType(sender.Owner, ToolStripDropDownMenu).AutoClose = False 'this messes with topmost
        If e.Button = MouseButtons.Right Then
            If sender.CheckState <> CheckState.Indeterminate Then
                sender.CheckState = CheckState.Indeterminate
            Else
                sender.CheckState = CheckState.Unchecked
            End If
        End If
        If e.Button = MouseButtons.Left Then sender.Checked = Not sender.Checked

        My.Settings.KeepOnOverview = sender.CheckState = CheckState.Indeterminate

    End Sub
    Private Sub KeepToolStripMenuItem_Mouseleave(sender As ToolStripMenuItem, e As EventArgs) Handles KeepToolStripMenuItem.MouseLeave
        CType(sender.Owner, ToolStripDropDownMenu).AutoClose = True
    End Sub

    Private Sub MoveToolStripMenuItem_DropDownOpened(sender As ToolStripMenuItem, e As EventArgs) Handles MoveToolStripMenuItem.DropDownOpened
        Dim menuPos As Point = sender.DropDown.Bounds.Location
        For Each tsmi As ToolStripMenuItem In sender.DropDownItems.OfType(Of ToolStripMenuItem).Where(Function(mi) mi.Tag IsNot Nothing)
            Dim hndl As IntPtr = DirectCast(tsmi.Tag.item2, Process).GetWindowHandle 'mainwindowhandle reports null for attached ScalAs. replaced with a fields in IPC
            Dim rcOtherScala As RECT

            If IsIconic(hndl) Then
                Dim wp As New WINDOWPLACEMENT With {.length = Runtime.InteropServices.Marshal.SizeOf(GetType(WINDOWPLACEMENT))}
                GetWindowPlacement(hndl, wp)
                rcOtherScala = wp.normalPosition
            Else
                GetWindowRect(hndl, rcOtherScala)
            End If
            Dim targetPos As Point = New Point(rcOtherScala.left + (rcOtherScala.right - rcOtherScala.left) / 2, rcOtherScala.top + (rcOtherScala.bottom - rcOtherScala.top) / 2)
            Dim menuitPos As Point = menuPos + tsmi.Bounds.Location - New Point(tsmi.Bounds.Height / 2, tsmi.Bounds.Height / 2)
            tsmi.Image = DrawArrow(menuitPos, targetPos)
        Next
    End Sub
    Public SidebarScalA As Process = Nothing
    Private Sub SidebarModeToolStripMenuItem_MouseUp(sender As ToolStripMenuItem, e As MouseEventArgs) Handles SidebarModeToolStripMenuItem.MouseUp
        If sender.Checked AndAlso e.Button = MouseButtons.Right Then
            sender.Checked = False
            IPC.SelectAlt(SidebarScalA.Id, 0)
            SidebarScalA = Nothing
            If sender.HasDropDown Then
                For Each item As ToolStripMenuItem In sender.DropDownItems
                    item.Checked = False
                Next
            End If
        End If
    End Sub

    Private Sub SidebarModeToolStripMenuItem_DropDownOpening(sender As ToolStripMenuItem, e As EventArgs) Handles SidebarModeToolStripMenuItem.DropDownOpening
        Dim otherScalAs As List(Of Process) = IPC.EnumOtherScalAs.ToList
        sender.DropDownItems.Clear()
        If otherScalAs.Count = 0 Then
            sender.DropDownItems.Add(NoOtherScalAsToolStripMenuItem)
        Else
            Dim Rang = otherScalAs.Select(Function(p) New ToolStripMenuItem(p.ProcessName,
                                                                            Nothing,
                                                                            AddressOf SelectSidebarTarget) With {.Tag = p,
                                                                                                                 .Checked = (SidebarScalA IsNot Nothing AndAlso p.Id = SidebarScalA.Id)
                                                                                                                }).ToArray
            sender.DropDownItems.AddRange(Rang)
        End If
    End Sub

    Private Sub SelectSidebarTarget(sender As ToolStripMenuItem, e As EventArgs)
        SidebarScalA = sender.Tag
    End Sub

    Private Sub SidebarModeToolStripMenuItem_DropDownOpened(sender As ToolStripMenuItem, e As EventArgs) Handles SidebarModeToolStripMenuItem.DropDownOpened
        Dim menuPos As Point = sender.DropDown.Bounds.Location
        For Each tsmi As ToolStripMenuItem In sender.DropDownItems.OfType(Of ToolStripMenuItem).Where(Function(mi) mi.Tag IsNot Nothing)
            Dim hndl As IntPtr = DirectCast(tsmi.Tag, Process).GetWindowHandle 'mainwindowhandle reports null for attached ScalAs. replaced with a fields in IPC
            Dim rcOtherScala As RECT

            If IsIconic(hndl) Then
                Dim wp As New WINDOWPLACEMENT With {.length = Runtime.InteropServices.Marshal.SizeOf(GetType(WINDOWPLACEMENT))}
                GetWindowPlacement(hndl, wp)
                rcOtherScala = wp.normalPosition
            Else
                GetWindowRect(hndl, rcOtherScala)
            End If
            Dim targetPos As Point = New Point(rcOtherScala.left + (rcOtherScala.right - rcOtherScala.left) / 2, rcOtherScala.top + (rcOtherScala.bottom - rcOtherScala.top) / 2)
            Dim menuitPos As Point = menuPos + tsmi.Bounds.Location - New Point(tsmi.Bounds.Height / 2, tsmi.Bounds.Height / 2)
            tsmi.Image = DrawArrow(menuitPos, targetPos)
        Next

        'TODO: figure out why this won't work.
        'Dim tooltipHWnd = FindWindow("WindowsForms10.tooltips_class32.app.0.141b42a_r9_ad1", Nothing)
        'SetWindowPos(tooltipHWnd, SWP_HWND.TOP, -1, -1, -1, -1, SetWindowPosFlags.DoNotActivate) ' Or SetWindowPosFlags.IgnoreMove)

        BringTooltipToTop()

    End Sub

    Private Sub BringTooltipToTop()
        EnumWindows(Function(hWnd, lParam)
                        If IsWindowVisible(hWnd) Then
                            Dim className As New System.Text.StringBuilder(256)
                            GetClassName(hWnd, className, className.Capacity)
                            If className.ToString().Contains("tooltips_class32") Then
                                SetWindowPos(hWnd, SWP_HWND.TOP, -1, -1, -1, -1, SetWindowPosFlags.DoNotActivate Or SetWindowPosFlags.IgnoreMove Or SetWindowPosFlags.IgnoreResize)
                                Return False 'stop enumeration, note: IsWindowVisible is needed as enumeration includes non-visible tts
                            End If
                        End If
                        Return True 'continue enumeration
                    End Function, IntPtr.Zero)
    End Sub
    Private Function DrawArrow(startPoint As Point, endPoint As Point) As Image

        Dim bmp As New Bitmap(16, 16)

        Using g As Graphics = Graphics.FromImage(bmp)
            ' Calculate the angle between the two points
            Dim angle As Double = Math.Atan2(endPoint.Y - startPoint.Y, endPoint.X - startPoint.X) * 180 / Math.PI - 90

            g.TranslateTransform(8, 8) ' Translate to the center of the bitmap
            g.RotateTransform(angle) ' Rotate based on the angle

            g.DrawImage(My.Resources.gnome_maps16, New Point(-8, -8))

            g.ResetTransform() ' Reset the transformations
        End Using

        Return bmp
    End Function

    Private Async Sub MoveTo_Click(sender As ToolStripMenuItem, e As EventArgs)
        Dim ap As AstoniaProcess = sender.Tag.item1
        Dim sp As Process = sender.Tag.Item2
        dBug.Print($"moving {ap.Name} to {sp.Id} {sp.ProcessName}")
        IPC.AddToWhitelistOrRemoveFromBL(sp.Id, ap.Id)

        If KeepToolStripMenuItem.Checked Then Exit Sub

        Dim i = 0
        Do
            Await Task.Delay(50)
            i += 1
        Loop Until IPC.AddToWhitelistOrRemoveFromBL(sp.Id) = 0 OrElse i >= 20
        If IPC.AddToWhitelistOrRemoveFromBL(sp.Id) = 0 Then
            If My.Settings.Whitelist Then
                topSortList.RemoveAll(Function(it) it = ap.UserName)
                botSortList.RemoveAll(Function(it) it = ap.UserName)
            Else
                blackList.Add(ap.UserName)
            End If
            My.Settings.topSort = String.Join(vbCrLf, blackList.Concat(topSortList))
            My.Settings.botSort = String.Join(vbCrLf, blackList.Concat(botSortList))

            apSorter = New AstoniaProcessSorter(topSortList, botSortList)

            Await Task.Delay(100)
            Detach(True)
        End If
    End Sub
    Private Sub CmsAlt_Closed(sender As Object, e As ToolStripDropDownClosedEventArgs) Handles cmsAlt.Closed
        If TypeOf sender.SourceControl Is AButton Then
            Dim but As AButton = sender.sourcecontrol
            If Not but.Contains(MousePosition) Then
                but.BackColor = If(My.Settings.DarkMode, Color.DarkGray, Color.FromArgb(&HFFE1E1E1))
            End If
        End If
        AButton.ActiveOverview = My.Settings.gameOnOverview
        Me.TopMost = My.Settings.topmost
    End Sub
    Private TTinit As Boolean = False

    Private Sub CmsAlt_Opened(sender As ContextMenuStrip, e As EventArgs) Handles cmsAlt.Opened
        AButton.ActiveOverview = False
        Task.Run(Sub() Me.BeginInvoke(Sub() CloseAllButNameToolStripMenuItem.Visible = AstoniaProcess.ListProcesses(blackList, True).Any(Function(ap As AstoniaProcess) ap.Id <> sender.Tag.Id)))

#If DEBUG Then
        If TTinit Then
            TTinit = False
            'find tooltip window
            EnumWindows(Function(w As IntPtr, l As IntPtr)
                            Dim pid As Integer
                            Dim thread = GetWindowThreadProcessId(w, pid)
                            If pid <> scalaPID Then Return True
                            If Not GetWindowClass(w).ToLower.Contains("tooltips_class32") Then Return True
                            Debug.Print($"Found tooltip {thread} ""{GetWindowText(w)}"" sender.handle {sender.Handle}")
                            Debug.Print($"ga root {GetAncestor(w, GA_ROOT)} {GetAncestor(sender.Handle, GA_ROOT)}")
                            Debug.Print($"ga parent {GetAncestor(w, GA_PARENT)} {GetAncestor(sender.Handle, GA_PARENT)}")
                            Debug.Print($"ga rootowner {GetAncestor(w, GA_ROOTOWNER)} {GetAncestor(sender.Handle, GA_ROOTOWNER)}")

                            If GetAncestor(w, GA_PARENT) <> GetAncestor(sender.Handle, GA_PARENT) Then Return True

                            'trying to fix tooltip phasing in/out when it gets bumped due to not fitting working area

                            'fixed by using own tooltip

                            Return False
                        End Function, IntPtr.Zero)
        End If
#End If


    End Sub
    Private Sub SortSubToolStripMenuItem_MouseEnter(sender As ToolStripMenuItem, e As EventArgs) Handles SortSubToolStripMenuItem.MouseEnter
        If MouseButtons And MouseButtons.Right = MouseButtons.Right Then
            sender.Image = My.Resources.gear_wheel
        End If
    End Sub
    Private Sub SortSubToolStripMenuItem_MouseLeave(sender As ToolStripMenuItem, e As EventArgs) Handles SortSubToolStripMenuItem.MouseLeave
        sender.Image = Nothing
    End Sub
    Private Sub SortSubToolStripMenuItem_MouseDown(sender As ToolStripMenuItem, e As MouseEventArgs) Handles SortSubToolStripMenuItem.MouseDown
        If e.Button = MouseButtons.Right Then
            sender.Image = My.Resources.gear_wheel
        End If
    End Sub
    Private Sub SortSubToolStripMenuItem_MouseUp(sender As ToolStripMenuItem, e As MouseEventArgs) Handles SortSubToolStripMenuItem.MouseUp
        If e.Button = MouseButtons.Right Then
            FrmSettings.Tag = FrmSettings.tabSortAndBL
            FrmSettings.Show()
            FrmSettings.BringToFront()
            cmsAlt.Close()
        End If
    End Sub

    Private Sub SortSubToolStripMenuItem_DropDownOpening(sender As ToolStripMenuItem, e As EventArgs) Handles SortSubToolStripMenuItem.DropDownOpening

        For Each item In sender.DropDownItems.OfType(Of ToolStripMenuItem)
            item.CheckState = CheckState.Unchecked
            item.Image = EmptyIcon
        Next

        Dim AltName As String = DirectCast(sender.Tag, AstoniaProcess).UserName

        Dim topContains As Boolean = topSortList.Contains(AltName)
        Dim botContains As Boolean = botSortList.Contains(AltName)

        If topContains Then
            TopFirstToolStripMenuItem.CheckState = CheckState.Indeterminate
            TopLastToolStripMenuItem.CheckState = CheckState.Indeterminate
            TopFirstToolStripMenuItem.Image = Nothing
            TopLastToolStripMenuItem.Image = Nothing
        End If

        If botContains Then
            BotFirstToolStripMenuItem.CheckState = CheckState.Indeterminate
            BotLastToolStripMenuItem.CheckState = CheckState.Indeterminate
            BotFirstToolStripMenuItem.Image = Nothing
            BotLastToolStripMenuItem.Image = Nothing
        End If

        If topSortList.FirstOrDefault() = AltName Then
            TopFirstToolStripMenuItem.CheckState = CheckState.Checked
            TopLastToolStripMenuItem.CheckState = CheckState.Unchecked
            TopFirstToolStripMenuItem.Image = Nothing
        End If
        If topSortList.LastOrDefault() = AltName Then
            TopLastToolStripMenuItem.CheckState = CheckState.Checked
            TopFirstToolStripMenuItem.CheckState = CheckState.Unchecked
            TopLastToolStripMenuItem.Image = Nothing
        End If

        NoneSortToolStripMenuItem.Checked = Not (topContains OrElse botContains)
        If NoneSortToolStripMenuItem.Checked Then NoneSortToolStripMenuItem.Image = Nothing

        If botSortList.FirstOrDefault() = AltName Then
            BotFirstToolStripMenuItem.CheckState = CheckState.Checked
            BotLastToolStripMenuItem.CheckState = CheckState.Unchecked
            BotFirstToolStripMenuItem.Image = Nothing
        End If
        If botSortList.LastOrDefault() = AltName Then
            BotLastToolStripMenuItem.CheckState = CheckState.Checked
            BotFirstToolStripMenuItem.CheckState = CheckState.Unchecked
            BotLastToolStripMenuItem.Image = Nothing
        End If
    End Sub

    Private Sub NoneSortToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles NoneSortToolStripMenuItem.Click,
            TopFirstToolStripMenuItem.Click, TopLastToolStripMenuItem.Click,
            BotFirstToolStripMenuItem.Click, BotLastToolStripMenuItem.Click
        Dim AltName As String = DirectCast(sender.OwnerItem.Tag, AstoniaProcess).UserName
        dBug.Print($"Apply sorting {AltName} {sender.Tag}")

        topSortList.Remove(AltName)
        botSortList.Remove(AltName)

        Select Case sender.Tag
            Case -2
                topSortList.Insert(0, AltName)
            Case -1
                topSortList.Add(AltName)
            Case 1
                botSortList.Insert(0, AltName)
            Case 2
                botSortList.Add(AltName)
        End Select

        My.Settings.topSort = String.Join(vbCrLf, blackList.Concat(topSortList))
        My.Settings.botSort = String.Join(vbCrLf, blackList.Concat(botSortList))

        apSorter = New AstoniaProcessSorter(topSortList, botSortList)

    End Sub
    Private Sub CloseAllIdle_Click(sender As ToolStripMenuItem, e As EventArgs) Handles CloseAllIdleToolStripMenuItem.Click

        For Each pp As AstoniaProcess In AstoniaProcess.EnumSomeone
            If sender.Tag?.id = pp.Id AndAlso sender.Tag?.name = "Someone" Then Continue For
            'PostMessage(pp.MainWindowHandle, &H100, Keys.F12, IntPtr.Zero)
            pp.CloseOrKill()
        Next

    End Sub

    Friend Shared ReadOnly iconCache As New ConcurrentDictionary(Of String, Bitmap)
    Friend Shared ReadOnly bigIconCache As New ConcurrentDictionary(Of String, Bitmap)

    'Private ReadOnly foldericon As Bitmap = GetIcon(SpecialDirectories.Temp, True)
    'Private ReadOnly folderHbm As IntPtr = foldericon.GetHbitmap(Color.Black)

    Private Function TryGetIconFromCache(qli As QLInfo, ByRef ico As Bitmap) As Boolean

        If ScaledScrollable.Scaling < 1.25! Then
            If iconCache.TryGetValue(qli.path, ico) Then
                ico = ico.AsTransparent(If(qli.hidden, If(My.Settings.DarkMode, 0.4, 0.5), 1)) _
                 .addOverlay(If(My.Settings.QLResolveLnk AndAlso ((qli.path.ToLower.EndsWith(".lnk") AndAlso qli.target?.EndsWith("\"c)) OrElse qli.pointsToDir), My.Resources.shortcutOverlay, Nothing), True)
                Return True
            End If
        Else
            If bigIconCache.TryGetValue(qli.path, ico) Then
                ico = ico.AsTransparent(If(qli.hidden, If(My.Settings.DarkMode, 0.4, 0.5), 1)) _
                 .addOverlay(If(My.Settings.QLResolveLnk AndAlso ((qli.path.ToLower.EndsWith(".lnk") AndAlso qli.target?.EndsWith("\"c)) OrElse qli.pointsToDir), My.Resources.shortcutOverlay, Nothing), True)
                Return True
            End If
        End If
        Return False


        'If iconCache.TryGetValue(qli.path, ico) Then
        '    ico = ico.AsTransparent(If(qli.hidden, If(My.Settings.DarkMode, 0.4, 0.5), 1)) _
        '         .addOverlay(If(My.Settings.QLResolveLnk AndAlso ((qli.path.ToLower.EndsWith(".lnk") AndAlso qli.target?.EndsWith("\"c)) OrElse qli.pointsToDir), My.Resources.shortcutOverlay, Nothing), True)
        '    Return True
        'End If

        'Return False
    End Function

    Private Function GetSetIconFromCache(qli As QLInfo, Optional small As Boolean? = Nothing) As Bitmap
        If String.IsNullOrEmpty(qli.path) Then Return Nothing

        Try
            If ScaledScrollable.Scaling < 1.25! OrElse small IsNot Nothing AndAlso small = True Then
                Return iconCache.GetOrAdd(qli.path, AddressOf GetIcon)
            Else
                Return bigIconCache.GetOrAdd(qli.path, AddressOf GetBigIcon)
            End If

        Catch
            Debug.Print("GetIcon Exception")
            Return Nothing
        End Try

        'Try
        '    Return iconCache.GetOrAdd(qli.path, AddressOf GetIconFromFile) _
        '                    .AsTransparent(If(qli.hidden, If(My.Settings.DarkMode, 0.4, 0.5), 1)) _
        '                    .addOverlay(If(My.Settings.QLResolveLnk AndAlso ((qli.path.ToLower.EndsWith(".lnk") AndAlso qli.target?.EndsWith("\"c)) OrElse qli.pointsToDir), My.Resources.shortcutOverlay, Nothing), True)
        'Catch ex As Exception
        '    dBug.Print($"GetIcon Exception {ex.Message}")
        '    Return Nothing
        'End Try
    End Function

    Public Function EvictIconCacheItem(item As String)
        If item.ToLower.EndsWith(".url") Then DefURLicons.Clear()
        Return iconCache.TryRemove(item, Nothing)
    End Function

    Public Sub EvictNonWatchedIcons()
        For Each pth In iconCache.Keys.ToList
            If Not {".lnk", ".exe", ".url"}.Contains(IO.Path.GetExtension(pth).ToLower) AndAlso Not pth.EndsWith("\") Then
                iconCache.TryRemove(pth, Nothing)
            End If
        Next
    End Sub




    Public Function GetIconFromFile(PathName As String, Optional deffolder As Boolean = False, Optional supressCacheMiss As Boolean = False) As Bitmap
#If DEBUG Then
        If Not supressCacheMiss Then dBug.Print($"iconCahceMiss: {PathName}")
#End If

        Dim bm As Bitmap = Nothing
        Dim fi As New SHFILEINFOW
        Dim ico As Icon = Nothing

        If PathName.EndsWith("\") Then

            Dim flags As UInteger = SHGFI_ICON Or SHGFI_SMALLICON
            If deffolder Then flags = flags Or SHGFI_USEFILEATTRIBUTES

            SHGetFileInfoW(PathName, FILE_ATTRIBUTE_DIRECTORY, fi, System.Runtime.InteropServices.Marshal.SizeOf(fi), flags)
            If fi.hIcon = IntPtr.Zero Then
                dBug.Print("hIcon empty: " & Runtime.InteropServices.Marshal.GetLastWin32Error)
                Return Nothing
            Else
                ico = Icon.FromHandle(fi.hIcon)
                bm = ico.ToBitmap
                DestroyIcon(ico.Handle)
                Return bm
            End If

        Else 'not a folder
            If PathName.ToLower.EndsWith(".url") Then
                Try

                    'Dim iconPath As String = Nothing
                    Dim iconIndex As Integer = 0
                    Dim iconFilePath As String = Nothing
                    Dim URLTarget As String = Nothing


                    For Each line In IO.File.ReadLines(PathName)
                        If line.StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase) Then
                            iconFilePath = line.Substring("IconFile=".Length).Trim()
                        ElseIf line.StartsWith("IconIndex=", StringComparison.OrdinalIgnoreCase) Then
                            Integer.TryParse(line.Substring("IconIndex=".Length).Trim(), iconIndex)
                        ElseIf line.StartsWith("URL=", StringComparison.OrdinalIgnoreCase) Then
                            URLTarget = line.Substring("URL=".Length).Trim()
                        End If
                    Next

                    If String.IsNullOrEmpty(iconFilePath) AndAlso Not String.IsNullOrEmpty(URLTarget) AndAlso URLTarget.Substring(0, 8).Contains("://") AndAlso URLTarget.Length > 3 Then
                        Dim proto = URLTarget.Split(":")(0)
                        If {"https", "http", "ftp"}.Contains(proto) Then bm = GetDefaultBrowserIcon(proto)
                        If bm IsNot Nothing Then Return bm
                    End If

                    If Not String.IsNullOrEmpty(iconFilePath) Then
                        Dim hIcoA As IntPtr() = {IntPtr.Zero}
                        Dim ret As Integer = ExtractIconEx(iconFilePath, iconIndex, Nothing, hIcoA, 1)
                        Debug.Print($"ExtractIconEx {ret} ""{iconFilePath}"" {iconIndex} ""{PathName}""")
                        ico = Icon.FromHandle(hIcoA(0))

                        'Dim ret = ExtractIcon(IntPtr.Zero, iconFilePath, iconIndex)
                        'ico = Icon.FromHandle(ret)

                        bm = ico.ToBitmap
                        DestroyIcon(ico.Handle)

                        If bm IsNot Nothing Then Return bm
                    Else
                        'todo: invoke windows url icon handler to get the icon

                        'error: this loads incorrect icon
                        Dim ret = SHGetFileInfoW(PathName, FILE_ATTRIBUTE_NORMAL, fi, Marshal.SizeOf(fi), SHGFI_USEFILEATTRIBUTES Or SHGFI_SMALLICON Or SHGFI_ICON)
                        ico = Icon.FromHandle(fi.hIcon)
                        bm = ico.ToBitmap
                        DestroyIcon(ico.Handle)
                        If bm IsNot Nothing Then Return bm
                    End If

                Catch ex As Exception
                    Debug.Print("Failed to load .url icon: " & ex.Message)
                End Try
            End If

            Dim list As IntPtr = SHGetFileInfoW(PathName, 0, fi, System.Runtime.InteropServices.Marshal.SizeOf(fi), SHGFI_SYSICONINDEX Or SHGFI_SMALLICON)

            If list = IntPtr.Zero Then
                Dim lastError = Runtime.InteropServices.Marshal.GetLastWin32Error()
                dBug.Print($"SHGetFileInfoW list empty: {lastError}")
            End If
            Dim hIcon As IntPtr = ImageList_GetIcon(list, fi.iIcon, 0)
            ImageList_Destroy(list)
            If hIcon = IntPtr.Zero Then
                Dim lastError = Runtime.InteropServices.Marshal.GetLastWin32Error()
                dBug.Print($"ImageList_GetIcon empty: {lastError}")
            End If
            Try
                ico = Icon.FromHandle(hIcon)
                bm = ico.ToBitmap

            Catch ex As Exception
                bm = Nothing
            End Try

        End If
        DestroyIcon(If(ico?.Handle, IntPtr.Zero))
        ico?.Dispose()

        Return bm
    End Function
    Private folderIcon As Bitmap = GetIconFromFile(FileIO.SpecialDirectories.Temp & "\", True, True)
    Private folderIconWithOverlay = folderIcon.addOverlay(My.Resources.shortcutOverlay, True)
    Dim bigfoldericon As Bitmap = GetBigIcon(SpecialDirectories.Temp, True)
    Dim bigFolderIconWithOverlay As Bitmap = bigfoldericon.addOverlay(My.Resources.shortcutOverlay, True)
    Public Function GetBigIcon(pathname As String, Optional deFolder As Boolean = False) As Bitmap
        Dim bm As Bitmap = Nothing
        Dim fi As New SHFILEINFOW
        Dim ico As Icon
        Dim iconPath As String = pathname

        Dim flags = SHGFI_ICON Or SHGFI_LARGEICON
        If deFolder Then
            flags = flags Or SHGFI_USEFILEATTRIBUTES
            SHGetFileInfoW(pathname, FILE_ATTRIBUTE_DIRECTORY, fi, System.Runtime.InteropServices.Marshal.SizeOf(fi), flags)
            If fi.hIcon = IntPtr.Zero Then
                Debug.Print("hIcon empty: " & Runtime.InteropServices.Marshal.GetLastWin32Error)
                Throw New Exception
            End If
            ico = Icon.FromHandle(fi.hIcon)
            bm = ico.ToBitmap
            DestroyIcon(ico.Handle)
            Return bm
        End If
        If pathname.EndsWith("\") Then
            If Not IO.File.Exists(IO.Path.Combine(pathname, "desktop.ini")) Then
                Return bigfoldericon
            Else
                SHGetFileInfoW(pathname, FILE_ATTRIBUTE_DIRECTORY, fi, System.Runtime.InteropServices.Marshal.SizeOf(fi), flags)
                If fi.hIcon = IntPtr.Zero Then
                    Debug.Print("hIcon empty: " & Runtime.InteropServices.Marshal.GetLastWin32Error)
                    Throw New Exception
                End If
                ico = Icon.FromHandle(fi.hIcon)
                bm = ico.ToBitmap
                DestroyIcon(ico.Handle)
            End If
        Else 'not a folder

            If pathname.ToLower.EndsWith(".url") Then
                Try

                    'Dim iconPath As String = Nothing
                    Dim iconIndex As Integer = 0
                    Dim iconFilePath As String = Nothing
                    Dim URLTarget As String = Nothing


                    For Each line In IO.File.ReadLines(pathname)
                        If line.StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase) Then
                            iconFilePath = line.Substring("IconFile=".Length).Trim()
                        ElseIf line.StartsWith("IconIndex=", StringComparison.OrdinalIgnoreCase) Then
                            Integer.TryParse(line.Substring("IconIndex=".Length).Trim(), iconIndex)
                        ElseIf line.StartsWith("URL=", StringComparison.OrdinalIgnoreCase) Then
                            URLTarget = line.Substring("URL=".Length).Trim()
                        End If
                    Next

                    Debug.Print($"urlT {URLTarget}")

                    If String.IsNullOrEmpty(iconFilePath) AndAlso Not String.IsNullOrEmpty(URLTarget) AndAlso URLTarget.Substring(0, 8).Contains("://") AndAlso URLTarget.Length > 3 Then
                        Dim proto = URLTarget.Split(":")(0)
                        Debug.Print(proto)
                        If {"https", "http", "ftp"}.Contains(proto) Then bm = GetDefaultBrowserIcon(proto)
                        If bm IsNot Nothing Then Return bm
                    End If

                    If Not String.IsNullOrEmpty(iconFilePath) Then
                        Dim hIcoA As IntPtr() = {IntPtr.Zero}
                        Dim ret As Integer = ExtractIconEx(iconFilePath, iconIndex, hIcoA, Nothing, 1)
                        Debug.Print($"ExtractIconEx {ret} ""{iconFilePath}"" {iconIndex} ""{pathname}""")
                        ico = Icon.FromHandle(hIcoA(0))

                        'Dim ret = ExtractIcon(IntPtr.Zero, iconFilePath, iconIndex)
                        'ico = Icon.FromHandle(ret)

                        bm = ico.ToBitmap
                        DestroyIcon(ico.Handle)

                        Return bm
                    Else
                        'todo: invoke windows url icon handler to get the icon

                        'error: this loads incorrect icon
                        Dim ret = SHGetFileInfoW(pathname, FILE_ATTRIBUTE_NORMAL, fi, Marshal.SizeOf(fi), SHGFI_USEFILEATTRIBUTES Or SHGFI_LARGEICON Or SHGFI_ICON)
                        ico = Icon.FromHandle(fi.hIcon)
                        bm = ico.ToBitmap
                        DestroyIcon(ico.Handle)
                        Return bm
                    End If

                Catch ex As Exception
                    Debug.Print("Failed to load .url icon: " & ex.Message)
                End Try
            End If 'url

            Dim list As IntPtr = SHGetFileInfoW(iconPath, 0, fi, System.Runtime.InteropServices.Marshal.SizeOf(fi), SHGFI_SYSICONINDEX Or SHGFI_LARGEICON)

            If list = IntPtr.Zero Then
                Dim lastError = Runtime.InteropServices.Marshal.GetLastWin32Error()
                Debug.Print($"SHGetFileInfoW list empty: {lastError}")
            End If
            Dim hIcon As IntPtr = ImageList_GetIcon(list, fi.iIcon, 0)
            ImageList_Destroy(list)
            If hIcon = IntPtr.Zero Then
                Dim lastError = Runtime.InteropServices.Marshal.GetLastWin32Error()
                Debug.Print($"ImageList_GetIcon empty: {lastError}")
            End If
            ico = Icon.FromHandle(hIcon)

            bm = ico.ToBitmap

            DestroyIcon(ico.Handle)

            If pathname.ToLower.EndsWith(".lnk") Then
                Dim oLink As Object = CreateObject("WScript.Shell").CreateShortcut(pathname)
                Dim target As String = oLink.TargetPath
                If IO.Directory.Exists(target) Then
                    Using g As Graphics = Graphics.FromImage(bm)
                        g.DrawImage(My.Resources.shortcutOverlay, New Rectangle(New Point, bm.Size))
                    End Using
                End If
            End If

        End If


        DestroyIcon(ico.Handle)
        ico.Dispose()

        Return bm
    End Function


    Public Function GetIcon(pathname As String, Optional defFolder As Boolean = False) As Bitmap

        'Debug.Print($"iconCahceMiss: {pathname}")

        Dim bm As Bitmap = Nothing
        Dim fi As New SHFILEINFOW
        Dim ico As Icon
        Dim iconPath As String = pathname
        Dim index = 0

        If pathname.EndsWith("\") OrElse defFolder Then
            Dim flags = SHGFI_ICON Or SHGFI_SMALLICON
            If defFolder Then
                flags = flags Or SHGFI_USEFILEATTRIBUTES
            End If
            SHGetFileInfoW(pathname, FILE_ATTRIBUTE_DIRECTORY, fi, System.Runtime.InteropServices.Marshal.SizeOf(fi), flags)
            If fi.hIcon = IntPtr.Zero Then
                Debug.Print("hIcon empty: " & Runtime.InteropServices.Marshal.GetLastWin32Error)
                Throw New Exception
            End If
            ico = Icon.FromHandle(fi.hIcon)
            bm = ico.ToBitmap
            DestroyIcon(ico.Handle)
        Else 'not a folder

            If pathname.ToLower.EndsWith(".url") Then
                Try

                    'Dim iconPath As String = Nothing
                    Dim iconIndex As Integer = 0
                    Dim iconFilePath As String = Nothing
                    Dim URLTarget As String = Nothing


                    For Each line In IO.File.ReadLines(pathname)
                        If line.StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase) Then
                            iconFilePath = line.Substring("IconFile=".Length).Trim()
                        ElseIf line.StartsWith("IconIndex=", StringComparison.OrdinalIgnoreCase) Then
                            Integer.TryParse(line.Substring("IconIndex=".Length).Trim(), iconIndex)
                        ElseIf line.StartsWith("URL=", StringComparison.OrdinalIgnoreCase) Then
                            URLTarget = line.Substring("URL=".Length).Trim()
                        End If
                    Next

                    Debug.Print($"urlT {URLTarget}")

                    If String.IsNullOrEmpty(iconFilePath) AndAlso Not String.IsNullOrEmpty(URLTarget) AndAlso URLTarget.Substring(0, 8).Contains("://") AndAlso URLTarget.Length > 3 Then
                        Dim proto = URLTarget.Split(":")(0)
                        Debug.Print(proto)
                        If {"https", "http", "ftp"}.Contains(proto) Then bm = GetDefaultBrowserIcon(proto)
                        If bm IsNot Nothing Then Return bm
                    End If

                    If Not String.IsNullOrEmpty(iconFilePath) Then
                        Dim hIcoA As IntPtr() = {IntPtr.Zero}
                        Dim ret As Integer = ExtractIconEx(iconFilePath, iconIndex, Nothing, hIcoA, 1)
                        Debug.Print($"ExtractIconEx {ret} ""{iconFilePath}"" {iconIndex} ""{pathname}""")
                        ico = Icon.FromHandle(hIcoA(0))

                        'Dim ret = ExtractIcon(IntPtr.Zero, iconFilePath, iconIndex)
                        'ico = Icon.FromHandle(ret)

                        bm = ico.ToBitmap
                        DestroyIcon(ico.Handle)

                        Return bm
                    Else
                        'todo: invoke windows url icon handler to get the icon

                        'error: this loads incorrect icon
                        Dim ret = SHGetFileInfoW(pathname, FILE_ATTRIBUTE_NORMAL, fi, Marshal.SizeOf(fi), SHGFI_USEFILEATTRIBUTES Or SHGFI_SMALLICON Or SHGFI_ICON)
                        ico = Icon.FromHandle(fi.hIcon)
                        bm = ico.ToBitmap
                        DestroyIcon(ico.Handle)
                        Return bm
                    End If

                Catch ex As Exception
                    Debug.Print("Failed to load .url icon: " & ex.Message)
                End Try
            End If

            Dim list As IntPtr = SHGetFileInfoW(iconPath, 0, fi, System.Runtime.InteropServices.Marshal.SizeOf(fi), SHGFI_SYSICONINDEX Or SHGFI_SMALLICON)

            If list = IntPtr.Zero Then
                Dim lastError = Runtime.InteropServices.Marshal.GetLastWin32Error()
                Debug.Print($"SHGetFileInfoW list empty: {lastError}")
            End If
            Dim hIcon As IntPtr = ImageList_GetIcon(list, fi.iIcon, 0)
            ImageList_Destroy(list)
            If hIcon = IntPtr.Zero Then
                Dim lastError = Runtime.InteropServices.Marshal.GetLastWin32Error()
                Debug.Print($"ImageList_GetIcon empty: {lastError}")
            End If
            ico = Icon.FromHandle(hIcon)

            bm = ico.ToBitmap

            DestroyIcon(ico.Handle)

            If pathname.ToLower.EndsWith(".lnk") Then
                Dim oLink As Object = CreateObject("WScript.Shell").CreateShortcut(pathname)
                Dim target As String = oLink.TargetPath
                If IO.Directory.Exists(target) Then
                    Using g As Graphics = Graphics.FromImage(bm)
                        g.DrawImage(My.Resources.shortcutOverlay, New Rectangle(New Point, bm.Size))
                    End Using
                End If
            End If

        End If


        DestroyIcon(ico.Handle)
        ico.Dispose()

        Return bm ' New Bitmap(bm, New Size(16, 16))
    End Function

    Public Shared DefURLicons As ConcurrentDictionary(Of String, Bitmap) = New ConcurrentDictionary(Of String, Bitmap)

    Function GetDefaultBrowserIcon(urlScheme As String) As Bitmap
        urlScheme = urlScheme.ToLowerInvariant()
        Debug.Print($"getDefBrowserIcon {urlScheme} {DefURLicons.Keys.Contains(urlScheme)}")
        Return DefURLicons.GetOrAdd(urlScheme,
                           Function(proto)
                               dBug.Print($"DefURLicon cachemiss {proto}")

                               Dim progId As String = Nothing

                               ' 1. Try UserChoice (per-user)
                               Using key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(GetUserChoiceKeyPath(proto))
                                   If key IsNot Nothing Then
                                       progId = TryCast(key.GetValue("ProgId"), String)
                                   End If
                               End Using

                               ' 2. Fallback: system-wide association
                               ' Uncomment if you want to support fallback:
                               'If String.IsNullOrEmpty(progId) Then
                               '    Using key = Registry.ClassesRoot.OpenSubKey(proto)
                               '        If key IsNot Nothing Then
                               '            progId = TryCast(key.GetValue(Nothing), String)
                               '        End If
                               '    End Using
                               'End If

                               If String.IsNullOrEmpty(progId) Then Return Nothing

                               RegistryWatcher.Init(proto)

                               ' 3. Get DefaultIcon for the ProgId
                               Using iconKey = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(progId & "\DefaultIcon")
                                   If iconKey IsNot Nothing Then
                                       Dim iconValue = TryCast(iconKey.GetValue(Nothing), String)
                                       If Not String.IsNullOrEmpty(iconValue) Then
                                           iconValue = iconValue.Trim()
                                           Dim idx As Integer = 0
                                           Dim pth As String
                                           If iconValue.Contains(",") Then
                                               Dim parts() As String = iconValue.Split(",")
                                               pth = parts(0).Trim
                                               Integer.TryParse(parts(1).Trim, idx)
                                           Else
                                               pth = iconValue
                                           End If
                                           pth = pth.Trim(""""c)

                                           Dim icns() As IntPtr = {IntPtr.Zero}
                                           Dim ret = ExtractIconEx(pth, idx, {IntPtr.Zero}, icns, 1)

                                           If ret = 0 OrElse icns(0) = IntPtr.Zero Then Return Nothing

                                           Dim icn As Icon = Icon.FromHandle(icns(0))
                                           Dim bm = icn.ToBitmap
                                           DestroyIcon(icn.Handle)
                                           Return bm
                                       End If
                                   End If
                               End Using

                               Return Nothing
                           End Function)
    End Function

    Private Shared ReadOnly nsSorter As IComparer(Of String) = New NaturalStringSorter

    Private Function ParseDir(pth As String) As List(Of ToolStripItem)
        Dim menuItems As New List(Of ToolStripItem)
        Dim isEmpty As Boolean = True
        'Const ICONTIMEOUT = 50
        Const TOTALTIMEOUT = 2000
        Dim timedout As Boolean = False

        Dim watch As Stopwatch = Stopwatch.StartNew()

        Dim Dirs As New ConcurrentBag(Of ToolStripItem)
        Dim ilDirs As New ConcurrentBag(Of ToolStripItem)
        Dim Files As New ConcurrentBag(Of ToolStripItem)
        Dim ilFiles As New ConcurrentBag(Of ToolStripItem)

        cts = New Threading.CancellationTokenSource
        cantok = cts.Token

        clipBoardInfo = GetClipboardFilesAndAction()

        Dim opts As New ParallelOptions With {.CancellationToken = cantok, .MaxDegreeOfParallelism = Math.Max(1, usableCores - 2)}
        Dim hiddencount As Integer = 0
        Try
            IO.Directory.EnumerateFileSystemEntries(pth).GetEnumerator()?.Dispose()
        Catch ex As Exception
            Dim path As String = IO.Path.GetDirectoryName(pth.TrimEnd("\"c))
            If Not path.EndsWith("\"c) Then path &= "\"c
            Dim msgparts As String() = ex.Message.Replace(path, "").Split("'"c)
            Dim message As String
            If msgparts.Length = 3 Then
                message = "'"c & msgparts(1) & "'"c & vbCrLf & msgparts(0) & msgparts(2).Trim()
            ElseIf msgparts.Length >= 3 Then
                Dim pathstart As Integer = ex.Message.IndexOf("'"c)
                Dim pathend As Integer = ex.Message.LastIndexOf("'"c)
                message = ex.Message.Substring(pathstart, pathend - pathstart + 1).Replace(path, "") & vbCrLf & ex.Message.Substring(0, pathstart) & ex.Message.Substring(pathend + 1).Trim
            Else
                message = ex.Message
            End If
            menuItems.Add(New ToolStripMenuItem("<Access Denied>", My.Resources.denied) With {.Enabled = False, .ToolTipText = message})
            Return menuItems

        End Try
        Try
            For Each data As WIN32_FIND_DATAW In EnumerateData(pth, True, cantok)
                Dim fulldirs As String = IO.Path.Combine(pth, data.cFileName)

                Dim attr As System.IO.FileAttributes = data.dwFileAttributes
                Dim hidden As Boolean = False
                If attr.HasFlag(System.IO.FileAttributes.Hidden) OrElse attr.HasFlag(System.IO.FileAttributes.System) Then
                    Threading.Interlocked.Increment(hiddencount)
                    hidden = True
                End If

                Dim vis As Boolean = Not hidden OrElse ctrlshift_pressed OrElse My.Settings.QLShowHidden
                Dim dispname As String = System.IO.Path.GetFileName(fulldirs)

                Dim qli As New QLInfo With {.path = fulldirs & "\", .hidden = hidden, .name = dispname}

                Dim ico As Bitmap = Nothing
                Dim needsLoad As Boolean = False
                If Not TryGetIconFromCache(qli, ico) Then
                    needsLoad = IO.File.Exists(qli.path & "Desktop.ini")
                    ico = If(ScaledScrollable.Scaling < 1.25!, folderIcon, bigfoldericon)
                    If hidden Then
                        ico = ico.AsTransparent(If(My.Settings.DarkMode, 0.4, 0.5))
                    End If
                End If

                Dim smenu As New ScaledScrollable.ToolStripMenuItem(If(vis, dispname.Replace("&", "&&"), "*Hidden*"), ico) With {.Tag = qli, .Visible = vis, .DoubleClickEnabled = True, .Checked = clipBoardInfo.Files?.Contains(fulldirs)}

                If needsLoad Then
                    ilDirs.Add(smenu)
                End If


                'Me.BeginInvoke(Sub()
                smenu.DropDownItems.Add("(Dummy)").Enabled = False

                AddHandler smenu.MouseDown, AddressOf QL_MouseDown
                AddHandler smenu.DoubleClick, AddressOf DblClickDir
                AddHandler smenu.DropDownOpening, AddressOf ParseSubDir
                AddHandler smenu.DropDownOpened, AddressOf QL_DropDownOpened
                'AddHandler smenu.DropDownOpened, AddressOf DeferredIconLoading
                AddHandler smenu.DropDown.Closing, AddressOf CmsQuickLaunch_Closing
                'AddHandler smenu.DropDown.Closed, AddressOf QL_DropDownClosed

                AddHandler smenu.Paint, AddressOf QLMenuItem_Paint
                '              End Sub)

                Dirs.Add(smenu)
                If vis Then
                    isEmpty = False
                End If
                If watch.ElapsedMilliseconds > TOTALTIMEOUT Then
                    timedout = True
                End If
            Next

            For Each data As WIN32_FIND_DATAW In EnumerateData(pth, False, cantok).Where(Function(p) QLFilter.Contains(System.IO.Path.GetExtension(p.cFileName).ToLower))
                Dim fullLink As String = IO.Path.Combine(pth, data.cFileName)

                Dim attr As System.IO.FileAttributes = data.dwFileAttributes 'New System.IO.FileInfo(fullLink).Attributes
                Dim hidden As Boolean = False
                If attr.HasFlag(System.IO.FileAttributes.Hidden) OrElse attr.HasFlag(System.IO.FileAttributes.System) Then
                    Threading.Interlocked.Increment(hiddencount)
                    hidden = True
                End If


                'don't add self to list
                If System.IO.Path.GetFileName(fullLink) = System.IO.Path.GetFileName(Environment.GetCommandLineArgs(0)) Then Continue For
                If fullLink = Environment.GetCommandLineArgs(0) Then Continue For
                Dim target As String = String.Empty

                Dim vis As Boolean = Not hidden OrElse ctrlshift_pressed OrElse My.Settings.QLShowHidden

                Dim qli As New QLInfo With {.path = fullLink, .hidden = hidden}

                If fullLink.ToLower.EndsWith(".lnk") Then

                    Dim lin As New ShellLinkInfo(fullLink)

                    target = lin.TargetPath

                    qli.target = target

                    If My.Settings.QLResolveLnk Then

                        qli.pointsToDir = lin.PointsToDir 'pointstodir can be false negative when access is denied

                        If lin.PointsToDir OrElse (Not String.IsNullOrEmpty(target) AndAlso CallAsTaskWithTimeout(AddressOf IO.Directory.Exists, target, 200)) Then

                            If Not qli.target.EndsWith("\"c) Then qli.target &= "\"

                            'Dim hid As Boolean = Not hidden OrElse ctrlshift_pressed OrElse My.Settings.QLShowHidden
                            Dim dispname As String = System.IO.Path.GetFileNameWithoutExtension(fullLink)
                            qli.name = dispname

                            Dim ico As Bitmap = Nothing
                            Dim needsLoad As Boolean = False

                            If Not TryGetIconFromCache(qli, ico) Then
                                needsLoad = True
                                ico = If(ScaledScrollable.Scaling < 1.25!, folderIconWithOverlay, bigFolderIconWithOverlay)
                                If hidden Then
                                    ico = ico.AsTransparent(If(My.Settings.DarkMode, 0.4, 0.5))
                                End If
                            Else
                                If Not String.IsNullOrEmpty(qli.target) AndAlso
                                       Not CallAsTaskWithTimeout(AddressOf IO.Directory.Exists, qli.target, 100) Then
                                    ico = ico.addOverlay(My.Resources.WarningOverlay, True) '.addOverlay(My.Resources.shortcutOverlay, True)
                                End If
                            End If

                            Dim smenu As New ScaledScrollable.ToolStripMenuItem(If(vis, dispname.Replace("&", "&&"), "*Hidden*"), ico) With {.Tag = qli, .Visible = vis, .DoubleClickEnabled = True, .Checked = clipBoardInfo.Files?.Contains(fullLink)}

                            If needsLoad Then
                                ilDirs.Add(smenu)
                            End If

                            'Me.BeginInvoke(Sub()

                            smenu.DropDownItems.Add("(Dummy)").Enabled = False

                            AddHandler smenu.MouseDown, AddressOf QL_MouseDown
                            AddHandler smenu.DoubleClick, AddressOf DblClickDir
                            AddHandler smenu.DropDownOpening, AddressOf ParseSubDir
                            AddHandler smenu.DropDownOpened, AddressOf QL_DropDownOpened
                            AddHandler smenu.DropDown.Closing, AddressOf CmsQuickLaunch_Closing
                            'AddHandler smenu.DropDown.Closed, AddressOf QL_DropDownClosed

                            AddHandler smenu.Paint, AddressOf QLMenuItem_Paint
                            '               End Sub)

                            addLinkWatcher(target, fullLink)

                            Dirs.Add(smenu)
                            If vis Then isEmpty = False

                            Continue For
                        End If
                    End If
                End If
                Dim linkName As String
                If hideExt.Contains(System.IO.Path.GetExtension(fullLink).ToLower) Then
                    linkName = System.IO.Path.GetFileNameWithoutExtension(fullLink)
                Else
                    linkName = System.IO.Path.GetFileName(fullLink)
                End If

                qli.name = linkName

                Dim icn As Bitmap = Nothing
                Dim needLoad As Boolean = False
                If Not TryGetIconFromCache(qli, icn) Then
                    needLoad = True
                    icn = EmptyIcon
                Else
                    If Not String.IsNullOrEmpty(qli.target) AndAlso
                           Not CallAsTaskWithTimeout(Function(p) (IO.File.Exists(p) OrElse IO.Directory.Exists(p)), qli.target, 100) Then
                        icn = icn.addOverlay(My.Resources.WarningOverlay, True)
                    End If
                End If
                Dim item As New ScaledScrollable.ToolStripMenuItem(If(vis, linkName.Replace("&", "&&"), "*Hidden*"), icn) With {.Tag = qli, .Visible = vis, .Checked = clipBoardInfo.Files?.Contains(fullLink)}

                If needLoad Then
                    ilFiles.Add(item)
                End If

                'Me.BeginInvoke(Sub()
                AddHandler item.MouseDown, AddressOf QL_MouseDown
                'AddHandler item.MouseEnter, AddressOf QL_MouseEnter
                'AddHandler item.MouseLeave, AddressOf QL_MouseLeave
                AddHandler item.Paint, AddressOf QLMenuItem_Paint
                '              End Sub)

                Files.Add(item)
                If vis Then
                    isEmpty = False
                End If
                If watch.ElapsedMilliseconds > TOTALTIMEOUT Then
                    timedout = True
                End If
            Next

        Catch ex As System.OperationCanceledException
            menuItems.Add(New ToolStripMenuItem("<Operation Canceled>", My.Resources.denied) With {.Enabled = False})
        End Try

        menuItems = Dirs.OrderBy(Function(d) CType(d.Tag, QLInfo).name, nsSorter).Concat(
                    Files.OrderBy(Function(f) CType(f.Tag, QLInfo).path, nsSorter)).ToList

        If timedout Then
            menuItems.Add(New ToolStripMenuItem("<TimedOut>") With {.Enabled = False})
        End If

        If isEmpty Then
            menuItems.Add(New ToolStripMenuItem("(Empty)", EmptyIcon) With {.Tag = New QLInfo With {.path = pth & "Empty"}, .Enabled = False, .ToolTipText = $"{If(hiddencount, $"Press Ctrl-Shift To reveal {hiddencount} Files/Dirs.{vbCrLf}", "")}Folder may still contain unwatched items.{vbCrLf}Go to Settings/QL and adjust Filter if you are missing files.{vbCrLf}{vbCrLf}RightMouseButton: Open ContextMenu"})
            'clipBoardInfo = GetClipboardFilesAndAction()
            'If clipBoardInfo.Files?.Count > 0 AndAlso clipBoardInfo.Files.Any(Function(f) IO.File.Exists(f) OrElse IO.Directory.Exists(f)) Then


            '    PasteSep = New ToolStripSeparator

            '    menuItems.Add(PasteSep)

            '    pasteTSItem = New ToolStripMenuItem("Paste ", Nothing, AddressOf ClipAction)

            '    menuItems.Add(pasteTSItem)
            '    If clipBoardInfo.Action.HasFlag(DragDropEffects.Link) Then
            '        pasteLinkTSItem = New ToolStripMenuItem("Paste Shortcut", Nothing, AddressOf ClipAction)
            '        menuItems.Add(pasteLinkTSItem)
            '    End If

            '    pasteTSItem.Tag = New MenuTag With {.path = pth & "Empty", .action = "Paste"}
            '    pasteLinkTSItem.Tag = New MenuTag With {.path = pth & "Empty", .action = "PasteLink"}

            '    If clipBoardInfo.Files.Count = 1 Then
            '        Dim fil As String = clipBoardInfo.Files(0)
            '        If Not (IO.File.Exists(fil) OrElse IO.Directory.Exists(fil)) Then
            '            Debug.Print("file/dir missing")
            '            PasteSep.Visible = False
            '            pasteTSItem.Visible = False
            '            pasteLinkTSItem.Visible = False
            '        Else
            '            Dim nm As String = IO.Path.GetFileName(fil)
            '            If String.IsNullOrEmpty(nm) Then nm = fil
            '            If hideExt.Contains(IO.Path.GetExtension(nm)) Then
            '                nm = IO.Path.GetFileNameWithoutExtension(nm)
            '            End If
            '            pasteTSItem.Text = $"{If(clipBoardInfo.Action.HasFlag(DragDropEffects.Move), "Move", "Paste")} ""{nm.CapWithEllipsis(16)}"""
            '            pasteTSItem.ToolTipText = If(nm.Length > 16, nm, "")

            '            If clipBoardInfo.Files(0).ToLower.EndsWith(".lnk") Then
            '                pasteLinkTSItem.Visible = False
            '            Else
            '                pasteLinkTSItem.Text = "Paste Shortcut"
            '            End If

            '            Task.Run(Sub()
            '                         Dim img = GetIconFromFile(fil, supressCacheMiss:=True)
            '                         Me.Invoke(Sub()
            '                                       pasteTSItem.Image = img
            '                                       If clipBoardInfo.Files(0).ToLower.EndsWith(".lnk") Then
            '                                           pasteTSItem.Image = img.addOverlay(My.Resources.shortcutOverlay)
            '                                       Else
            '                                           pasteLinkTSItem.Image = img.addOverlay(My.Resources.shortcutOverlay)
            '                                       End If
            '                                   End Sub)
            '                     End Sub)
            '        End If
            '    Else
            '        pasteTSItem.Text = $"{If(clipBoardInfo.Action.HasFlag(DragDropEffects.Move), "Move", "Paste")} Multiple ({clipBoardInfo.Files?.Count})"

            '        Dim idx = 0
            '        Dim sb As New Text.StringBuilder
            '        For Each clippath As String In clipBoardInfo.Files
            '            sb.AppendLine(IO.Path.GetFileName(clippath) & If(IO.Directory.Exists(clippath), "\", ""))
            '            idx += 1
            '            If idx >= 5 Then
            '                sb.AppendLine($"<and {clipBoardInfo.Files.Count - idx} more>")
            '                Exit For
            '            End If
            '        Next
            '        pasteTSItem.ToolTipText = sb.ToString

            '        pasteTSItem.Image = My.Resources.multiPaste

            '        pasteLinkTSItem.Text = "Paste Shortcuts"
            '        pasteLinkTSItem.Image = pasteTSItem.Image.addOverlay(My.Resources.shortcutOverlay)
            '    End If

            'End If
        End If

        'menuItems.Add(New ToolStripSeparator With {.Visible = isEmpty OrElse ctrlshift_pressed})
        'Dim addShortcutMenu As New ToolStripMenuItem("New", My.Resources.Add) With {.Tag = pth, .Visible = isEmpty OrElse ctrlshift_pressed}
        'addShortcutMenu.DropDownItems.Add("(Dummy)").Enabled = False
        'AddHandler addShortcutMenu.DropDownOpening, AddressOf AddShortcutMenu_DropDownOpening
        'AddHandler addShortcutMenu.DropDownOpened, AddressOf QL_DropDownOpened
        'menuItems.Add(addShortcutMenu)

        'cts?.Dispose()
        'cts = New Threading.CancellationTokenSource
        'cantok = cts.Token

        DeferredIconLoading(ilDirs, ilFiles, cantok)

        dBug.Print($"parsing ""{pth}"" took {watch.ElapsedMilliseconds} ms")
        Debug.Print($"ilDirs: {ilDirs.Count} {ilFiles.Count}")
        watch.Stop()
        Return menuItems
    End Function

    Dim EmptyIcon As New Bitmap(1, 1)

#If DEBUG Then
    Private Sub QL_DropDownClosed(sender As ToolStripDropDown, e As ToolStripDropDownClosedEventArgs)
        For Each it As ToolStripItem In sender.Items.Cast(Of ToolStripItem).ToArray
            If TypeOf it.Tag Is QLInfo Then
                'it.Dispose() 'this causes a disposed eception somewhere
            Else
                'it.Visible = True
            End If
        Next
    End Sub
#End If
    Public Sub DisposeMenuRecurse(items As ToolStripItemCollection)
        For Each item As ToolStripItem In items.Cast(Of ToolStripItem).ToArray
            If TypeOf item Is ToolStripMenuItem Then
                Dim tsmi As ToolStripMenuItem = item
                If tsmi.HasDropDownItems Then
                    DisposeMenuRecurse(tsmi.DropDown.Items)
                End If
            End If
            item.Dispose()
        Next
    End Sub

    Private Iterator Function EnumerateData(pth As String, dirs As Boolean, ct As CancellationToken) As IEnumerable(Of WIN32_FIND_DATAW)

        If ct.IsCancellationRequested Then Exit Function

        Dim findData As New WIN32_FIND_DATAW()
        Dim searchOp As Integer = If(dirs, 1, 0)

        Dim hFind As IntPtr = FindFirstFileExW(IO.Path.Combine(pth, "*.*"), FINDEX_INFO_LEVELS.FindExInfoBasic, findData, searchOp, IntPtr.Zero, 0)
        If hFind = New IntPtr(-1) Then
            Return
        End If
        Try
            Do
                If ct.IsCancellationRequested Then Exit Function

                Dim fname As String = findData.cFileName
                If fname <> "." AndAlso fname <> ".." Then

                    Dim isDir As Boolean = findData.dwFileAttributes.HasFlag(IO.FileAttributes.Directory) ' (findData.dwFileAttributes And FILE_ATTRIBUTE_DIRECTORY) <> 0
                    If dirs = isDir Then
                        'Debug.Print($"finddata ""{findData.cFileName}""")
                        Yield findData
                    End If

                End If

            Loop While FindNextFileW(hFind, findData)
        Finally
            FindClose(hFind)
        End Try

    End Function


    Private Sub QL_DropDownOpened(sender As ToolStripMenuItem, e As EventArgs)
        Dim handle = sender.DropDown.Handle

        Dim owner = GetWindowLong(handle, GWL_HWNDPARENT)
        Debug.Print($"Dropdown taskbar debug ""{owner}""")
        If owner = 0 Then
            'there is an activation issue here, don't know which window needs to be active for this to not occur
            'everything i've tried is more glitchy than the current bug
            SetWindowLong(handle, GWL_HWNDPARENT, GetWindowLong(cmsQuickLaunch.Handle, GWL_HWNDPARENT))
        End If

    End Sub

    Dim PasteSep As ToolStripSeparator = New ToolStripSeparator
    Dim pasteTSItem As ToolStripMenuItem = New ToolStripMenuItem("Paste ""Name""", Nothing, AddressOf ClipAction)
    Dim pasteLinkTSItem As ToolStripMenuItem = New ToolStripMenuItem("Paste Shortcut", Nothing, AddressOf ClipAction)

    'cannot rely on these, diff win version have diff icons for these
    'Public multiPasteBitmap As Bitmap = loadImageResBitmap(245)
    'Public shortcutOverlay As Bitmap = loadImageResBitmap(154)
    'Public warningOverlay As Bitmap = loadImageResBitmap(219) 'note this is incorrect in windows10

    Dim multipasteBitmapOverlay As Bitmap = My.Resources.multiPaste.addOverlay(My.Resources.shortcutOverlay)

    Public QLCtxMenuOpenedOn As ToolStripMenuItem

    Private Sub QLMenuItem_Paint(sender As ToolStripMenuItem, e As PaintEventArgs)
        If QLCtxMenuOpenedOn Is sender Then
            QLCtxMenuOpenedOn.Select()
        End If
    End Sub

    Private ctrlshift_pressed As Boolean = False
    Sub Application_Idle(sender As Object, e As EventArgs)
        If cmsQuickLaunch.Visible AndAlso My.Computer.Keyboard.CtrlKeyDown AndAlso My.Computer.Keyboard.ShiftKeyDown AndAlso Not ctrlshift_pressed Then
            ctrlshift_pressed = True
            SetVisRecurse(cmsQuickLaunch.Items)
        End If
    End Sub
    Sub SetHiddenRecurse(ByRef col As ToolStripItemCollection)
        Debug.Print($"sethidden")
        Dim hasVisible As Boolean = False
        Dim hiddencount As Integer = 0
        Dim menu As List(Of ToolStripItem) = col.Cast(Of ToolStripItem).ToList
        For Each it As ToolStripItem In menu
            If TypeOf it.Tag Is QLInfo AndAlso CType(it.Tag, QLInfo).hidden Then
                it.Text = "*Hidden*"
                it.Visible = False
                Dim item As ToolStripMenuItem = it
                hiddencount += 1
                If item?.HasDropDown AndAlso item?.DropDown.Visible Then item.DropDown.Close()
            ElseIf it.Text <> "(Empty)" Then
                hasVisible = True
            End If
            If TypeOf it Is ToolStripMenuItem Then
                Dim item As ToolStripMenuItem = it
                If item?.HasDropDown AndAlso item?.DropDown.Visible Then
                    SetHiddenRecurse(item.DropDownItems)
                End If
            End If

        Next
        If Not hasVisible Then
            Dim emptyitem As ToolStripMenuItem = menu.FirstOrDefault(Function(i) i.Text = "(Empty)")
            If emptyitem IsNot Nothing Then
                emptyitem.Visible = True
            Else
                emptyitem = New ToolStripMenuItem("(Empty)") With {.Enabled = False}
                col.Add(emptyitem)
            End If
            emptyitem.ToolTipText = $"{If(hiddencount, $"Press Ctrl-Shift To reveal {hiddencount} Files/Dirs.{vbCrLf}", "")}" &
                                    "Folder may still contain unwatched items.{vbCrLf}Go to Settings/QL and adjust Filter if you are missing files." &
                                    "{vbCrLf}{vbCrLf}RightMouseButton: Open ContextMenu"

            If col.Count > 0 Then
                Dim rootItem As ToolStrip = col.Item(0).GetCurrentParent()
                If rootItem IsNot Nothing Then
                    Dim targetY As Integer = MousePosition.Y

                    Dim ownerItem = TryCast(rootItem, ToolStripDropDown)?.OwnerItem
                    If ownerItem IsNot Nothing Then
                        targetY = ownerItem.Bounds.Top
                    End If

                    rootItem.Location = New Point(rootItem.Location.X, targetY)
                End If
            End If
        End If
    End Sub
    Sub SetVisRecurse(col As ToolStripItemCollection)
        Task.Run(Sub()
                     Dim hasHidden As Boolean = False
                     Dim menu As List(Of ToolStripItem) = col.Cast(Of ToolStripItem).ToList
                     Parallel.ForEach(menu,
                            Sub(it)
                                Me.Invoke(Sub()
                                              If it.Text = "*Hidden*" AndAlso TypeOf it.Tag Is QLInfo Then
                                                  it.Text = CType(it.Tag, QLInfo).name.Replace("&", "&&")
                                                  hasHidden = True
                                              End If
                                              If it.Text <> "(Empty)" Then
                                                  If Not (it Is pasteLinkTSItem AndAlso clipBoardInfo.Files.Count = 1 AndAlso clipBoardInfo.Files(0).ToLower.EndsWith(".lnk")) Then
                                                      it.Visible = True
                                                  End If
                                              End If
                                          End Sub)
                                If TypeOf it Is ToolStripMenuItem Then
                                    Dim item As ToolStripMenuItem = it
                                    If item.HasDropDown AndAlso item.DropDown.Visible Then
                                        SetVisRecurse(item.DropDownItems)
                                    End If
                                End If
                            End Sub)
                     If hasHidden Then
                         Dim ei As ToolStripMenuItem = menu.FirstOrDefault(Function(it) it.Text = "(Empty)")
                         If ei IsNot Nothing AndAlso ei.Visible Then
                             Me.Invoke(Sub() ei.Visible = False)
                             Dim itemstohide As New List(Of ToolStripItem)
                             For Each itm As ToolStripItem In menu.SkipWhile(Function(it) TypeOf it IsNot ToolStripSeparator).Skip(1) 'hide items below 1st separator
                                 itemstohide.Add(itm)
                                 If TypeOf itm Is ToolStripSeparator AndAlso itemstohide.Count > 1 Then
                                     For Each it As ToolStripItem In itemstohide
                                         Me.Invoke(Sub() it.Visible = False)
                                     Next
                                     Exit For 'itm
                                 End If
                             Next 'itm
                         End If
                     End If
                 End Sub)
    End Sub

    Private Sub CmsQuickLaunch_Closing(sender As Object, e As ToolStripDropDownClosingEventArgs) Handles cmsQuickLaunch.Closing ', item.DropDownClosing

        'For Each it As ToolStripMenuItem In CType(sender.items, ToolStripItemCollection).Cast(Of ToolStripItem).Where(Function(mi) TypeOf mi.Tag Is QLInfo)
        '    Dim qli As QLInfo = it.Tag
        '    If qli.invalidTarget Then
        '        'EvictIconCacheItem(qli.path)
        '    End If
        'Next


        If My.Computer.Keyboard.CtrlKeyDown AndAlso
                (e.CloseReason = ToolStripDropDownCloseReason.ItemClicked OrElse e.CloseReason = ToolStripDropDownCloseReason.AppFocusChange) Then
            e.Cancel = True
            Return
        End If
        cts?.Cancel()
    End Sub

    Private Sub DeferredIconLoading(Dirs As IEnumerable(Of ToolStripItem), Files As IEnumerable(Of ToolStripItem), ct As Threading.CancellationToken)
        Task.Run(Sub()
                     Dim items = Files.Concat(Dirs).ToList
                     'Dim Owner = items.FirstOrDefault(Function(i) i.Owner IsNot Nothing)?.Owner
                     'Dim dd As ToolStripDropDownMenu = TryCast(If(Owner, cmsQuickLaunch), ToolStripDropDownMenu)
                     Try
                         Dim opts As New ParallelOptions With {.CancellationToken = ct, .MaxDegreeOfParallelism = Math.Max(1, usableCores - 2)}
                         Parallel.ForEach(items, opts,
                                          Sub(it As ToolStripMenuItem)
                                              Dim qli As QLInfo = it.Tag
                                              Dim ico = GetSetIconFromCache(qli)
                                              If qli.hidden Then
                                                  ico = ico.AsTransparent(If(My.Settings.DarkMode, 0.4, 0.5))
                                              End If
                                              If qli.path.EndsWith(".lnk") AndAlso Not String.IsNullOrEmpty(qli.target) AndAlso
                                                Not CallAsTaskWithTimeout(Function(p) IO.File.Exists(p) OrElse IO.Directory.Exists(p), qli.target, 500) Then
                                                  ico = ico.addOverlay(My.Resources.WarningOverlay, True)
                                                  If My.Settings.QLResolveLnk AndAlso qli.pointsToDir Then ico = ico.addOverlay(My.Resources.shortcutOverlay, True)
                                              End If
                                              'results.Add(New KeyValuePair(Of ToolStripMenuItem, Image)(it, ico))
                                              If Not ct.IsCancellationRequested Then
                                                  Me.BeginInvoke(Sub()
                                                                     If Not IsDisposed AndAlso Not it.IsDisposed AndAlso Not ct.IsCancellationRequested Then
                                                                         SetImageWithoutLayout(it, ico)
                                                                     End If
                                                                 End Sub)
                                              End If
                                          End Sub)

                     Catch ex As System.OperationCanceledException
                         dBug.Print("deferrediconloading operationCanceled")
                     Catch
                         dBug.Print("deferredIconLoading general exception")
                     End Try
                 End Sub, ct)
    End Sub


    ' Private PropImageField As Reflection.FieldInfo = GetType(ToolStripItem).GetField("PropImage", Reflection.BindingFlags.Static Or Reflection.BindingFlags.NonPublic)

    Private PropertiesProperty As Reflection.PropertyInfo = GetType(ToolStripItem).GetProperty("Properties", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)

    Private PropertyStoreSetObject As Reflection.MethodInfo =
             GetType(ToolStripItem).Assembly.GetType("System.Windows.Forms.PropertyStore") _
                                            .GetMethod("SetObject", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.Public Or Reflection.BindingFlags.NonPublic,
                                                                         Nothing, New Type() {GetType(Integer), GetType(Object)}, Nothing)

    Private PropImageKey As Integer = GetType(ToolStripItem).GetField("PropImage", Reflection.BindingFlags.Static Or Reflection.BindingFlags.NonPublic).GetValue(Nothing)

    Public Sub SetImageWithoutLayout(it As ToolStripItem, img As Image)

        PropertyStoreSetObject.Invoke(PropertiesProperty.GetValue(it), New Object() {PropImageKey, img})

        it.Invalidate(New Rectangle(New Point, New Size(it.Height, it.Height)))

    End Sub
    Public Sub CloseOtherDropDowns(items As ToolStripItemCollection, Optional keep As HashSet(Of ToolStripMenuItem) = Nothing)
        If keep Is Nothing Then keep = New HashSet(Of ToolStripMenuItem)
        For Each it As ToolStripMenuItem In items.OfType(Of ToolStripMenuItem)
            ' Recursively close all dropdowns of the current item
            If it.HasDropDownItems AndAlso it.DropDown.Visible Then
                CloseOtherDropDowns(it.DropDownItems, keep)
                If Not keep.Contains(it) Then
                    it.DropDown.Close()
                    dBug.Print($"Closing dropdown of {it.Text}")
                End If
            End If
        Next
    End Sub

    Private Sub ParseSubDir(sender As ToolStripMenuItem, e As EventArgs) ' Handles DummyToolStripMenuItem.DropDownOpening
        dBug.Print($"{sender.OwnerItem}")
        dBug.Print($"{sender}")

        Dim keep As New HashSet(Of ToolStripMenuItem)
        Dim curr = sender.OwnerItem
        While curr IsNot Nothing
            keep.Add(curr)
            curr = curr.OwnerItem
        End While

        CloseOtherDropDowns(cmsQuickLaunch.Items, keep)
        Dim qli As QLInfo = sender.Tag
        'Dim target = If(sender.Tag.length >= 4, sender.Tag(3), sender.Tag(0))
        Dim target = If(String.IsNullOrEmpty(qli.target), qli.path, qli.target)

        'DisposeMenuRecurse(sender.DropDownItems)
        sender.DropDownItems.Clear()
        'Dim olditems = New ToolStripItemCollection(sender.Owner, sender.DropDownItems.Cast(Of ToolStripItem).ToArray)

        If CallAsTaskWithTimeout(AddressOf IO.Directory.Exists, target, 750) Then
            sender.DropDownItems.AddRange(ParseDir(target).ToArray)
        Else
            Dim dirname As String = IO.Path.GetDirectoryName(target.TrimEnd("\"c))
            Debug.Print($"dir missing {dirname}")
            Dim name = "'"c & target.Replace(dirname, "").Trim("\"c) & "'"
            sender.DropDownItems.Add(New ToolStripMenuItem("<Error>", My.Resources.Warning) With {.Enabled = False, .ToolTipText = name & vbCrLf & "Target Directory Missing"})
        End If

    End Sub


    Private Sub AddShortcutMenu_DropDownOpening(sender As ToolStripMenuItem, e As EventArgs) 'Handles addShortcutMenu.DropDownOpening
        dBug.Print("addshortcut.sendertag:" & sender.Tag)
        sender.DropDownItems.Clear()
        Dim folderitem = New ToolStripMenuItem("Folder", folderIcon) With {.Tag = sender.Tag}
        AddHandler folderitem.MouseDown, AddressOf Ql_NewFolder
        sender.DropDownItems.Add(folderitem)
        sender.DropDownItems.Add(New ToolStripSeparator())

        For Each alt As AstoniaProcess In AstoniaProcess.Enumerate(blackList).OrderBy(Function(ap) ap.UserName)
            Dim item As ToolStripMenuItem = New ToolStripMenuItem(alt.UserName, alt.GetIcon?.ToBitmap) With {
                                               .Tag = {alt, sender.Tag}}
            AddHandler item.MouseDown, AddressOf CreateShortCut
            sender.DropDownItems.Add(item) ' sender.tag is parent menu location
        Next
        If sender.DropDownItems.Count = 2 Then
            sender.DropDownItems.Add("(None)").Enabled = False
        ElseIf sender.DropDownItems.Count > 3 Then
            sender.DropDownItems.Add(New ToolStripSeparator())
            Dim addallItem As ToolStripMenuItem = New ToolStripMenuItem("Add All", My.Resources.Add) With {.Tag = sender.Tag}
            AddHandler addallItem.MouseDown, AddressOf AddAllShortcuts
            sender.DropDownItems.Add(addallItem)
        End If
        'AddHandler sender.DropDown.Closing, Sub(sen As ToolStripDropDown, ev As ToolStripDropDownClosingEventArgs)
        '                                        If MouseButtons <> MouseButtons.Left AndAlso ev.CloseReason <> ToolStripDropDownCloseReason.CloseCalled Then
        '                                            Debug.Print("cancel dropDownClose")
        '                                            ev.Cancel = True
        '                                        End If
        '                                    End Sub
        'Dim parentItem As ToolStripMenuItem = TryCast(sender.OwnerItem, ToolStripMenuItem)
        'If parentItem IsNot Nothing Then
        '    AddHandler parentItem.DropDown.Closing, Sub(sen As ToolStripDropDown, ev As ToolStripDropDownClosingEventArgs)
        '                                                ' Close this dropdown when the parent closes
        '                                                sender.DropDown.Close(ToolStripDropDownCloseReason.CloseCalled)
        '                                                Debug.Print("Closed child dropdown because parent closed.")
        '                                            End Sub
        'End If
    End Sub

    Private Sub CreateNewFolder(newpath As String)
        dBug.Print($"NewFolder:{newpath}")

        Dim rootFolder As String = newpath
        dBug.Print($"rootFolder: {rootFolder}")

        Dim newfolderPath As String = IO.Path.Combine(rootFolder, "New Folder")

        Dim i As Integer = 2
        While IO.Directory.Exists(newfolderPath)
            newfolderPath = IO.Path.Combine(rootFolder, $"New Folder ({i})")
            i += 1
        End While

        Dim folderName As String = IO.Path.GetFileName(newfolderPath)
        dBug.Print($"default folderName: {folderName}")

        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()

        ' Pass rootFolder (the parent directory) when isCreateFolder is True
        RenameMethod(rootFolder, folderName, isCreateFolder:=True)
    End Sub

    Private Sub Ql_NewFolder(sender As ToolStripMenuItem, e As MouseEventArgs)
        dBug.Print($"QlCtxNewFolder sender:{sender}")
        dBug.Print($"tag:    {sender?.Tag}")

        If e.Button <> MouseButtons.Left Then
            Exit Sub
        End If

        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()

        CreateNewFolder(sender.Tag)

    End Sub
    Private Shared ReadOnly pipe As Char() = {"|"c}
    Private Sub CreateShortCut(sender As ToolStripMenuItem, e As MouseEventArgs)

        dBug.Print($"CreateShortCut")
        dBug.Print($"sender.text {sender.Text}")

        If e IsNot Nothing AndAlso e.Button <> MouseButtons.Left Then
            Exit Sub
        End If

        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()

        Dim alt As AstoniaProcess = DirectCast(sender.Tag(0), AstoniaProcess)
        Dim ShortCutPath As String = sender.Tag(1)
        Dim ShortCutName As String = alt.UserName
        'If ShortCutName = "Someone" Then Exit Sub
        Dim ShortCutLink As String = ShortCutPath & "\" & ShortCutName & ".lnk"

        If System.IO.File.Exists(ShortCutLink) Then
            Select Case CustomMessageBox.Show(Me, $"""{alt.UserName}"" already exists. Overwrite?",
                           "Notice", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question)
                Case DialogResult.Yes
                    'do nothing
                Case DialogResult.No
                    Exit Sub
                Case Else
                    dBug.Print($"Cancel {sender.Tag} ""{sender.OwnerItem}"" {sender.Text}")
                    If sender.OwnerItem?.Text <> QlCtxNewMenu.Text Then Throw New Exception("Abort")
            End Select
        End If
        'Dim QS As New ManagementObjectSearcher(“Select * from Win32_Process WHERE ProcessID=" & alt.Id.ToString)
        'Dim objCol As ManagementObjectCollection = QS.Get

        Dim mos As Management.ManagementObject = New Management.ManagementObjectSearcher($“Select * from Win32_Process WHERE ProcessID={alt.Id}").Get()(0)

        Dim arguments As String = mos("commandline")

        If arguments = "" Then
            If CustomMessageBox.Show(Me, "Access denied!" & vbCrLf &
                           "Elevate ScalA to Administrator?" & vbCrLf &
                               "You will have to redo the shortcut creation.",
                               "Error", MessageBoxButtons.OKCancel, MessageBoxIcon.Error) _
               = DialogResult.Cancel Then Exit Sub
            My.Settings.Save()
            RestartSelf(True)
            End 'program
            Exit Sub
        End If
        dBug.Print("cmdline:" & arguments)
        If arguments.StartsWith("""") Then
            'arguments = arguments.Substring(1) 'skipped with startindex
            arguments = arguments.Substring(arguments.IndexOf("""", 1) + 1)
        Else
            For Each exe As String In My.Settings.exe.Split(pipe, StringSplitOptions.RemoveEmptyEntries).Select(Function(s) s.Trim.ToLower & ".exe")
                If arguments.ToLower.Contains(exe) Then
                    arguments = arguments.Substring(arguments.ToLower.IndexOf(exe) + exe.Length)
                End If
            Next
        End If



        If Not arguments.ToLower.Contains("-w") Then
            If CustomMessageBox.Show(Me, "Missing '-w' flag" & vbCrLf &
                               "Shortcut will currently not start in windowed mode" & vbCrLf &
                               "Would you like to add the '-w' flag for this shortcut?" & vbCrLf &
                              $"{arguments.Trim}",
                        "Warning", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) _
                = DialogResult.Yes Then arguments &= " -w "
        End If

        arguments = Strings.Join(arguments.Split("-").Distinct.ToArray, "-") 'remove duplicates

        dBug.Print("cmdline mang:" & arguments)

        Dim exepath As String = ""
        Try
            exepath = mos("ExecutablePath")
        Catch

        End Try

        Dim oLink As Object

        Try

            oLink = CreateObject("WScript.Shell").CreateShortcut(ShortCutLink)

            oLink.TargetPath = exepath
            oLink.Arguments = arguments.Trim()
            oLink.WorkingDirectory = alt.GetCurrentDirectory
            'oLink.WorkingDirectory = exepath.Substring(0, exepath.LastIndexOf("\"))
            oLink.WindowStyle = 1
            oLink.Save()
        Catch ex As Exception
            dBug.Print($"except: {ex.Message}")
            dBug.Print($"{ShortCutLink}")
        End Try

    End Sub

    Private Sub QlCtxAddAll(sender As Object, e As EventArgs)
        AddAllShortcuts(sender, Nothing)
    End Sub

    Private Sub AddAllShortcuts(sender As Object, e As MouseEventArgs)
        dBug.Print($"Add All ShortCuts")
        dBug.Print($"sender.tag {sender.tag}")

        If e IsNot Nothing AndAlso e.Button <> MouseButtons.Left Then
            Exit Sub
        End If

        Dim list As List(Of AstoniaProcess) = AstoniaProcess.Enumerate(blackList).OrderBy(Function(ap) ap.UserName).ToList

        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()

        Dim path As String = sender.tag
        If Not path.EndsWith("\") Then
            path = path.Substring(0, path.LastIndexOf("\") + 1)
            dBug.Print($"sanitized: {path}")
        End If

        For Each ap As AstoniaProcess In list
            dBug.Print($"adding {ap.UserName}")
            Try
                CreateShortCut(New ToolStripMenuItem(ap.UserName) With {.Tag = {ap, path}}, Nothing)
            Catch ex As Exception
                If ex.Message = "Abort" Then
                    Exit Sub
                Else
                    Throw
                End If
            End Try
        Next

    End Sub
    Shared scaleFixForm As MenuScaleFixForm = Nothing
    Private NotInheritable Class MenuScaleFixForm : Inherits Form
        Protected Overloads Overrides ReadOnly Property ShowWithoutActivation() As Boolean
            Get
                Return True
            End Get
        End Property
        Public Sub New(scrn As Screen)
            Me.FormBorderStyle = FormBorderStyle.None
            Me.BackColor = Color.Lime
            If FrmMain.chkDebug.Checked Then
                Me.Opacity = 0.1
            Else
                Me.TransparencyKey = Me.BackColor
            End If
            Me.TopMost = True
            Me.ShowInTaskbar = False
            Me.StartPosition = FormStartPosition.Manual
            Me.Bounds = scrn.WorkingArea
        End Sub

        Protected Overrides ReadOnly Property CreateParams As CreateParams
            Get
                Dim param = MyBase.CreateParams
                param.ExStyle = param.ExStyle Or WindowStylesEx.WS_EX_TRANSPARENT
                Return param
            End Get
        End Property

    End Class
    Private Sub CmsQuickLaunch_Opening(sender As ContextMenuStrip, e As System.ComponentModel.CancelEventArgs) Handles cmsQuickLaunch.Opening

        UntrapMouse(MouseButtonStale)

        If Not (My.Computer.Keyboard.ShiftKeyDown AndAlso Not My.Computer.Keyboard.CtrlKeyDown) Then
            If scaleFixForm Is Nothing Then
                dBug.Print("spawning scalefixform")
                scaleFixForm = New MenuScaleFixForm(If(sender.SourceControl Is Nothing, Screen.PrimaryScreen, Screen.FromControl(Me)))
                scaleFixForm.Show()
                Task.Run(Sub() Me.BeginInvoke(Sub() cmsQuickLaunch.Show(MousePosition, If(sender.SourceControl Is Nothing, ToolStripDropDownDirection.AboveLeft, ToolStripDropDownDirection.Default))))
                e.Cancel = True
                Exit Sub
            Else
                scaleFixForm.Bounds = If(sender.SourceControl Is Nothing, Screen.PrimaryScreen, Screen.FromPoint(MousePosition)).WorkingArea
            End If
        End If

        CloseOtherDropDowns(cmsQuickLaunch.Items, New HashSet(Of ToolStripMenuItem))
        cmsQuickLaunch.Close()
        Try
            AppActivate(scalaPID) 'fix right click drag bug
        Catch
        End Try
        'If Not My.Settings.MinMin OrElse Not AltPP?.isSDL Then Detach(False)
        ttMain.Hide(cboAlt)
        ttMain.Hide(btnStart)
        pbZoom.Visible = False
        AButton.ActiveOverview = False
        If My.Computer.Keyboard.ShiftKeyDown AndAlso Not My.Computer.Keyboard.CtrlKeyDown AndAlso sender.SourceControl Is Nothing Then
            dBug.Print($"ShowSysMenu {sender}")
            Dim pt As Point = sender.PointToClient(MousePosition)
            Me.ShowSysMenu(sender, New MouseEventArgs(MouseButtons.Right, 1, pt.X, pt.Y, 0))
            e.Cancel = True
            Exit Sub
        End If

        'tmrTick.Interval = 1000
        'DisposeMenuRecurse(sender.Items)
        sender.Items.Clear()

        If Not FileIO.FileSystem.DirectoryExists(My.Settings.links) Then My.Settings.links = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData) & "\ScalA"

        If Not FileIO.FileSystem.DirectoryExists(My.Settings.links) Then
            System.IO.Directory.CreateDirectory(My.Settings.links)
            System.IO.Directory.CreateDirectory(IO.Path.Combine(My.Settings.links, "Example Folder"))
        End If

        If My.Computer.Keyboard.CtrlKeyDown AndAlso My.Computer.Keyboard.ShiftKeyDown Then ctrlshift_pressed = True

        For Each ctrl As Control In cmsQuickLaunch.Controls
            ctrl.Width = 0 'this fixes menu staying wide when rescaling
        Next

        sender.Items.AddRange(ParseDir(IO.Path.GetFullPath(My.Settings.links)).ToArray)

        'sender.Items.Remove(scalingfixer)
        'If My.Computer.Keyboard.CtrlKeyDown Then
        '    sender.Items.Add(New ToolStripSeparator())
        '    sender.Items.Add("Select Folder", My.Resources.gear_wheel, AddressOf ChangeLinksDir)
        'End If

        'If sender.SourceControl Is btnStart AndAlso My.User.IsInRole(ApplicationServices.BuiltInRole.Administrator) Then
        '    sender.Items.Add(New ToolStripSeparator())
        '    sender.Items.Add("UnElevate", btnStart.Image, AddressOf UnelevateSelf).ToolTipText = $"Drop Admin Rights{vbCrLf}Use this If you can't use ctrl, alt and/or shift."
        'End If

        If fsWatchers.Count = 0 Then InitWatchers(My.Settings.links, fsWatchers)
        If shNotify = 0 Then RegisterShellNotify(Me.Handle)
        ' Dim dummy = FrmSettings.Visible 'needed or frmsettings reference in cmsQuickLaunch.Opened event may cause it to close


    End Sub

    'Private closeAllAtBottom As Boolean = True

    Private Sub cmsQuickLaunch_Opened(sender As ContextMenuStrip, e As EventArgs) Handles cmsQuickLaunch.Opened

        'Task.Run(Sub()
        '             If AstoniaProcess.EnumSomeone.Any() Then
        '                 If sender.SourceControl Is Nothing Then 'called from trayicon
        '                     Me.Invoke(Sub()
        '                                   sender.Items.Insert(0, New ToolStripSeparator())
        '                                   sender.Items.Insert(0, New ToolStripMenuItem("Close All Someone", My.Resources.moreF12, AddressOf CloseAllIdle_Click))
        '                               End Sub)
        '                     'closeAllAtBottom = False
        '                 Else
        '                     Me.Invoke(Sub()
        '                                   sender.Items.Add(New ToolStripSeparator())
        '                                   sender.Items.Add("Close All Someone", My.Resources.moreF12, AddressOf CloseAllIdle_Click)
        '                               End Sub)
        '                     'closeAllAtBottom = True
        '                 End If
        '             End If
        '         End Sub)


        '   QL wrong when opened from tray due to change in visiblity hidden items.

        If sender.SourceControl Is Nothing Then 'opened from tray

            Dim hwnd As IntPtr = sender.Handle

            Dim rcM As RECT 'clientrect
            GetClientRect(hwnd, rcM)

            Dim loc As Point = MousePosition - New Point(rcM.right, rcM.bottom)

            Dim pswa = Screen.PrimaryScreen.WorkingArea

            loc = New Point(Math.Max(pswa.X, loc.X), Math.Max(pswa.Y, loc.Y))

            ' move QL to correct loc
            SetWindowPos(hwnd, SWP_HWND.TOPMOST, loc.X, loc.Y, -1, -1, SetWindowPosFlags.IgnoreZOrder Or SetWindowPosFlags.IgnoreResize Or SetWindowPosFlags.DoNotActivate)
        End If

    End Sub

    Dim cts As New Threading.CancellationTokenSource
    Dim cantok As Threading.CancellationToken = cts.Token
    Private Sub CmsQuickLaunch_Closed(sender As ContextMenuStrip, e As ToolStripDropDownClosedEventArgs) Handles cmsQuickLaunch.Closed




        cts.Cancel() 'cancel deferred icon loading and setvis
        ctrlshift_pressed = False
        'sender.Items.Clear() 'this couses menu to stutter opening
        dBug.Print($"QL closed reason: {e.CloseReason} {caption_Mousedown}")

        'If cboAlt.SelectedIndex > 0 Then
        '    If (AltPP?.IsActive OrElse GetActiveProcessID() = scalaPID) AndAlso e.CloseReason <> ToolStripDropDownCloseReason.AppClicked Then
        '        AppActivate(scalaPID)
        '        If Me.WindowState = FormWindowState.Maximized Then 'Fixes astonia popping to front
        '            Attach(AltPP)
        '            AltPP?.Activate()
        '        End If
        '    End If
        'End If

        Task.Run(action:=Async Sub()
                             Await Task.Delay(25)
                             If Not Me.Disposing Then
                                 Try
                                     Me.Invoke(Sub()
                                                   If cmsQuickLaunch.Visible Then
                                                       dBug.Print("Double QL?")
                                                       Exit Sub 'this fixes closing on immediatly reopening QL, TODO: check if this affects scaling issue
                                                   End If
                                                   scaleFixForm?.Close()
                                                   scaleFixForm = Nothing
                                               End Sub)
                                 Catch
                                 End Try
                             End If
                         End Sub)

        'Dim dummy = Task.Run(Sub()
        '                         Threading.Thread.Sleep(25)
        'If Not caption_Mousedown Then Attach(AltPP)
        '                     End Sub)

        Dim unused = RestoreClicking()

    End Sub
    Private Sub QlCtxOpenAsAdmin(sender As MenuItem, e As EventArgs)
        dBug.Print($"QlCtxOpen sender:{sender}")
        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()
        OpenLnk(sender.Parent.Tag, New MouseEventArgs(MouseButtons.Left, 1, MousePosition.X, MousePosition.Y, 0), "RunAs")
    End Sub


    Private Sub QlCtxOpen(sender As MenuItem, e As EventArgs)
        dBug.Print($"QlCtxOpen sender:{sender}")
        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()
        OpenLnk(sender.Parent.Tag, New MouseEventArgs(MouseButtons.Left, 1, MousePosition.X, MousePosition.Y, 0))
    End Sub
    Private Sub QlCtxOpenAll(sender As MenuItem, e As EventArgs)
        dBug.Print($"QlCtxOpenAll sender:{sender}")
        Dim subitems As List(Of ToolStripMenuItem) = executableItems(DirectCast(sender.Parent.Tag, ToolStripMenuItem).DropDownItems.OfType(Of ToolStripMenuItem)).ToList

        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()
        If subitems.Count >= 10 Then
            If Not CustomMessageBox.Show(Me, $"This will open {subitems.Count} items.{vbCrLf}Continue?",
                                        "Confirm Opening", MessageBoxButtons.YesNo) = DialogResult.Yes Then
                dBug.Print($"Too many subitems {subitems.Count}")
                Exit Sub
            End If
        End If
        For Each ddi As ToolStripMenuItem In subitems
            OpenLnk(ddi, New MouseEventArgs(MouseButtons.Left, 1, MousePosition.X, MousePosition.Y, 0))
        Next
    End Sub

    Private Sub QlCtxRename(sender As MenuItem, e As EventArgs)
        Dim qli = CType(sender.Parent.Tag.Tag, QLInfo)
        Dim Path As String = qli.path
        Dim Name As String = qli.name

        dBug.Print($"QlCtxRename {Path} {Name}")
        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()
        RenameMethod(Path, Name)
    End Sub

    Private ReservedNames() As String = {"CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"}

    Public renameOpen As Boolean
    Private Sub RenameMethod(Path As String, currentName As String, Optional isCreateFolder As Boolean = False)
        Dim title As String = If(isCreateFolder, "Create New folder", $"Rename {currentName}")
        Dim EditBox As TextBox = Nothing
        Task.Run(action:=Async Sub()
                             Dim watch As Stopwatch = Stopwatch.StartNew()
                             Dim hndl As IntPtr
                             While watch.ElapsedMilliseconds < 2000 AndAlso hndl = IntPtr.Zero
                                 Await Task.Delay(25)
                                 EnumThreadWindows(ScalaThreadId, Function(h, l)
                                                                      If GetWindowClass(h) = ScalaClass AndAlso GetWindowText(h) = title Then
                                                                          hndl = h
                                                                          Return False
                                                                      End If
                                                                      Return True
                                                                  End Function, IntPtr.Zero)
                             End While

                             If hndl = IntPtr.Zero Then Exit Sub

                             If My.Settings.topmost Then SetWindowPos(hndl, SWP_HWND.TOPMOST, 0, 0, 0, 0, SetWindowPosFlags.IgnoreResize Or SetWindowPosFlags.IgnoreMove)
                             TaskbarManager.SetApplicationIdForSpecificWindow(hndl, "ScalA")

                             Dim RenameForm As Form = Control.FromHandle(hndl)

                             Me.Invoke(Sub() RenameForm.Icon = My.Resources.moa3)

                             'scaling fixes
                             If Environment.OSVersion.Version.Major >= 10 Then
                                 ScaleFixRenameDialog(RenameForm)
                                 HookRenameDialogDpi(hndl)
                             End If

                             EditBox = RenameForm.Controls.OfType(Of TextBox).FirstOrDefault
                             If EditBox IsNot Nothing Then
                                 AddHandler EditBox.KeyDown, AddressOf EditBox_KeyDown
                                 AddHandler EditBox.KeyPress, AddressOf EditBox_KeyPress

                                 ' Select only filename without extension (exclude folders, .lnk, .url)
                                 Dim isFolder As Boolean = isCreateFolder OrElse Path.EndsWith("\")
                                 Dim ext As String = System.IO.Path.GetExtension(Path).ToLower()
                                 Dim isHiddenExt As Boolean = hideExt.Contains(ext)
                                 If Not isFolder AndAlso Not isHiddenExt AndAlso currentName.Contains(".") Then
                                     Dim lastDot As Integer = currentName.LastIndexOf(".")
                                     If lastDot > 0 Then
                                         Me.Invoke(Sub() EditBox.Select(0, lastDot))
                                     End If
                                 End If
                             End If

                             watch.Stop()
                         End Sub)

        Dim screenWA = Screen.FromPoint(MousePosition).WorkingArea
        Dim dialogLeft = Math.Min(Math.Max(screenWA.Left, MousePosition.X - 177), screenWA.Right - 370)
        Dim dialogTop = Math.Min(Math.Max(screenWA.Top, MousePosition.Y - 76), screenWA.Bottom - 152)
        scaleFixForm?.Close()
        scaleFixForm = Nothing

        renameOpen = True

        Dim toName As String = InputBox("Enter New Name", title, currentName, dialogLeft, dialogTop).TrimStart().TrimEnd(" .")

        If EditBox IsNot Nothing Then
            RemoveHandler EditBox.KeyPress, AddressOf EditBox_KeyPress
            RemoveHandler EditBox.KeyDown, AddressOf EditBox_KeyDown
        End If

        renameOpen = False

        ' User cancelled or entered an empty name -> exit cleanly without touching disk or Undo stack
        If toName = "" Then Exit Sub

        If ReservedNames.Contains(IO.Path.GetFileNameWithoutExtension(toName).ToUpper) Then
            CustomMessageBox.Show(Me, $"Error {If(isCreateFolder, "creating", "renaming")} ""{toName}""{vbCrLf}The specified device name is invalid.", title, MessageBoxButtons.OK, MessageBoxIcon.Error)
            Exit Sub
        End If

        If isCreateFolder Then
            ' Create the folder once with the final chosen name (produces a single "Undo New Folder" entry)
            dBug.Print($"Creating folder ""{toName}"" in ""{Path}""")
            If Not ShellFileOperations.CreateFolderWithUndo(Path, toName) Then
                Dim sb As New System.Text.StringBuilder(1024)
                FormatMessage(Format_Message.FORMAT_MESSAGE_FROM_SYSTEM Or Format_Message.FORMAT_MESSAGE_IGNORE_INSERTS, 0,
                          Err.LastDllError, 0, sb, sb.Capacity, Nothing)
                CustomMessageBox.Show(Me, $"Error creating ""{toName}""{vbCrLf}{sb}", title, MessageBoxButtons.OK, MessageBoxIcon.Error)
            Else
                dBug.Print($"created folder ""{toName}""")
            End If
        ElseIf currentName <> toName Then
            ' Existing item rename path
            dBug.Print($"oldpath: {Path}")
            If hideExt.Contains(System.IO.Path.GetExtension(Path).ToLower) Then toName &= System.IO.Path.GetExtension(Path)
            If Path.EndsWith("\") Then Path = Path.TrimEnd("\")
            dBug.Print($"newpath: {System.IO.Path.GetDirectoryName(Path) & "\" & toName}")
            If Not ShellFileOperations.RenameWithUndo(Path, toName) Then
                Dim sb As New System.Text.StringBuilder(1024)
                FormatMessage(Format_Message.FORMAT_MESSAGE_FROM_SYSTEM Or Format_Message.FORMAT_MESSAGE_IGNORE_INSERTS, 0,
                          Err.LastDllError, 0, sb, sb.Capacity, Nothing)
                CustomMessageBox.Show(Me, $"Error renaming ""{currentName}"" to ""{toName}""{vbCrLf}{sb}", title, MessageBoxButtons.OK, MessageBoxIcon.Error)
            Else
                dBug.Print($"renamed to ""{toName}""")
            End If
        End If
    End Sub
    Public Sub ScaleFixRenameDialog(frm As Form)
        Me.Invoke(Sub() 'todo: this crashes on windows7 (getdpiforwindow and adjustwindowrectexfordpi not supported?)
                      Dim lbl As Label = frm.Controls.OfType(Of Label).FirstOrDefault
                      Dim ebx As TextBox = frm.Controls.OfType(Of TextBox).FirstOrDefault
                      Dim btn As List(Of Button) = frm.Controls.OfType(Of Button).ToList

                      Dim style = GetWindowLong(frm.Handle, GWL_STYLE)
                      Dim exStyle = GetWindowLong(frm.Handle, GWL_EXSTYLE)

                      Dim rc As RECT
                      rc.left = 0
                      rc.top = 0
                      rc.right = 353 'todo use same method as actual inputbox to determine width/height
                      rc.bottom = 50 + lbl.Size.Height

                      Dim dpi = GetDpiForWindowSafe(frm.Handle)
                      Dim scale As Single = dpi / 96.0!

                      AdjustWindowRectExForDpiSafe(rc, style, False, exStyle, dpi)

                      SetWindowPos(frm.Handle, IntPtr.Zero, 0, 0, rc.right - rc.left, rc.bottom - rc.top, SetWindowPosFlags.IgnoreMove Or SetWindowPosFlags.IgnoreZOrder)


                      ebx.Location = New Point(ebx.Location.X, ebx.Location.Y + 12 - 12 * scale)
                      ebx.Font = New Font(ebx.Font.FontFamily, 12 * scale, FontStyle.Regular, GraphicsUnit.Pixel)
                      frm.Invalidate(True)
                  End Sub)

    End Sub
    Public RenameWndProcOld As IntPtr
    Public RenameWndProcDelegate As WndProcDelegate

    Public Delegate Function WndProcDelegate(hWnd As IntPtr, msg As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr

    Public Sub HookRenameDialogDpi(hWnd As IntPtr)

        RenameWndProcDelegate = AddressOf RenameDialogWndProc

        RenameWndProcOld = SetWindowLongPtr(hWnd, GWL_WNDPROC, Marshal.GetFunctionPointerForDelegate(RenameWndProcDelegate))

        Debug.Print($"Subclassed rename dialog {hWnd}")

    End Sub

    Public Function RenameDialogWndProc(hWnd As IntPtr, msg As Integer, wParam As IntPtr, lParam As IntPtr) As IntPtr

        Select Case msg

            Case WM_DPICHANGED

                Dim newDpi As Integer = wParam.ToInt32() And &HFFFF
                Dim scale As Single = newDpi / 96.0!

                Dim frm As Form = Control.FromHandle(hWnd)
                Dim ebx As TextBox = frm.Controls.OfType(Of TextBox).FirstOrDefault
                Me.Invoke(Sub()
                              Debug.Print($"ebx.location {ebx.Location}")
                              ebx.Location = New Point(ebx.Location.X, 102 - 12 * scale)
                              ebx.Font = New Font(ebx.Font.FontFamily, 12 * scale, FontStyle.Regular, GraphicsUnit.Pixel)
                              frm.Invalidate(True)
                          End Sub)
            Case WM_GETDPISCALEDSIZE
                Dim newDpi As Integer = wParam.ToInt32() And &HFFFF

                Debug.Print($"WM_GETDPISCALEDSIZE {newDpi}")

                Dim clientRect As RECT
                GetClientRect(hWnd, clientRect)

                Dim clientW = clientRect.right - clientRect.left
                Dim clientH = clientRect.bottom - clientRect.top

                Debug.Print($"Current client {clientW}x{clientH}")

                Dim rc As New RECT
                rc.left = 0
                rc.top = 0
                rc.right = clientW
                rc.bottom = clientH

                Dim style = GetWindowLong(hWnd, GWL_STYLE)
                Dim exStyle = GetWindowLong(hWnd, GWL_EXSTYLE)

                AdjustWindowRectExForDpi(rc, style, False, exStyle, newDpi)

                Dim newWindowW = rc.right - rc.left
                Dim newWindowH = rc.bottom - rc.top

                Debug.Print($"Scaled window {newWindowW}x{newWindowH}")

                Marshal.StructureToPtr(New Size(newWindowW, newWindowH), lParam, False)

                Return 1

            Case WM_NCDESTROY

                Debug.Print("Rename dialog destroy")

                If RenameWndProcOld <> IntPtr.Zero Then

                    SetWindowLongPtr(hWnd, GWL_WNDPROC, RenameWndProcOld)

                    RenameWndProcOld = IntPtr.Zero

                End If

        End Select

        Return CallWindowProc(RenameWndProcOld, hWnd, msg, wParam, lParam)

    End Function
    Dim tt As ToolTip = Nothing

    Private Sub EditBox_KeyDown(sender As Object, e As KeyEventArgs)
        Dim eBox As TextBox = CType(sender, TextBox)

        If e.Control AndAlso e.KeyCode = Keys.Back Then
            EditBoxHelper.DeletePreviousWord(eBox.Handle)
            e.Handled = True
            e.SuppressKeyPress = True
        End If
    End Sub

    Dim ttCloseTask As Task = Nothing
    Dim ttCloseSw As Stopwatch = Nothing
    Private Sub EditBox_KeyPress(sender As Object, e As KeyPressEventArgs)
        Dim eBox As TextBox = CType(sender, TextBox)

        Debug.Print($"Edibox keydown {sender.GetType}")

        If tt Is Nothing Then tt = New Windows.Forms.ToolTip() With {
                                                    .IsBalloon = True,
                                                    .InitialDelay = 0,
                                                    .ShowAlways = True,
                                                    .ReshowDelay = 0}

        Dim htt As IntPtr = IntPtr.Zero
        EnumThreadWindows(ScalaThreadId, Function(hWnd, lParam)
                                             If Not IsWindowVisible(hWnd) Then Return True
                                             If GetWindowClass(hWnd).Contains("tooltips_class32") Then
                                                 htt = hWnd
                                                 Return False
                                             End If
                                             Return True
                                         End Function, IntPtr.Zero)


        If IO.Path.GetInvalidFileNameChars.Contains(e.KeyChar) AndAlso Not Char.IsControl(e.KeyChar) Then

            e.Handled = True

            Beep()

            ttCloseSw = Stopwatch.StartNew()

            If htt = IntPtr.Zero Then ' tt not visible
                Debug.Print("showing tt")
                tt.Show($"A file name can't contain any of the following characters:{vbCrLf}{vbTab} \ / : * ? "" < > |", eBox, 5, -64)
            End If
            Dim eboxHandle = eBox.Handle
            If ttCloseTask Is Nothing Then
                ttCloseTask = Task.Run(action:=Async Sub()
                                                   Do
                                                       Await Task.Delay(33)
                                                       'Debug.Print($"{GetAsyncKeyState(&H1)}")
                                                       If WindowFromPoint(MousePosition) <> eboxHandle Then
                                                           If (GetAsyncKeyState(Keys.LButton) And &H8000) <> 0 Then Exit Do
                                                           If (GetAsyncKeyState(Keys.RButton) And &H8000) <> 0 Then Exit Do
                                                           If (GetAsyncKeyState(Keys.MButton) And &H8000) <> 0 Then Exit Do
                                                           If (GetAsyncKeyState(Keys.XButton1) And &H8000) <> 0 Then Exit Do
                                                           If (GetAsyncKeyState(Keys.XButton2) And &H8000) <> 0 Then Exit Do
                                                       End If
                                                   Loop While ttCloseSw.ElapsedMilliseconds <= 10000
                                                   Me.Invoke(Sub()
                                                                 If Not eBox?.IsDisposed Then tt.Hide(eBox)
                                                             End Sub)
                                                   ttCloseTask = Nothing
                                                   ttCloseSw.Reset()
                                               End Sub)
            End If
        Else
            If htt <> IntPtr.Zero Then tt.Hide(eBox)
        End If
    End Sub

    Private Sub QlCtxDelete(sender As MenuItem, e As EventArgs)
        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()

        Dim Path As String = CType(sender.Parent.Tag.Tag, QLInfo).path
        Dim name As String = sender.Parent.Tag.Text

        dBug.Print($"Delete {Path}")
        Dim shiftdown = My.Computer.Keyboard.ShiftKeyDown
        Dim folderContentsMessage As String = vbCrLf
        If Path.EndsWith("\") Then
            Dim folderCount As Integer = System.IO.Directory.GetDirectories(Path, "*.*", IO.SearchOption.AllDirectories).Count
            Dim folS As String = If(folderCount = 1, "", "s")
            Dim filesCount As Integer = System.IO.Directory.GetFiles(Path, "*.*", IO.SearchOption.AllDirectories).Where(Function(f) IO.Path.GetFileName(f.ToLower) <> "desktop.ini").Count
            Dim filS As String = If(filesCount = 1, "", "s")
            folderContentsMessage &= $"This folder contains {folderCount} folder{folS} and {filesCount} file{filS}."
            If shiftdown OrElse CustomMessageBox.Show(Me, $"Are you sure you want to move ""{name}"" to the Recycle Bin?" & folderContentsMessage & $"{vbCrLf}Hold Shift to Permanently Delete.",
                                       "Confirm Delete", MessageBoxButtons.YesNo) = DialogResult.Yes Then
                My.Computer.FileSystem.DeleteDirectory(Path, FileIO.UIOption.OnlyErrorDialogs,
                         If(shiftdown OrElse My.Computer.Keyboard.ShiftKeyDown, FileIO.RecycleOption.DeletePermanently, FileIO.RecycleOption.SendToRecycleBin),
                         FileIO.UICancelOption.DoNothing)
            End If
        Else
            My.Computer.FileSystem.DeleteFile(Path, FileIO.UIOption.AllDialogs,
                         If(shiftdown, FileIO.RecycleOption.DeletePermanently, FileIO.RecycleOption.SendToRecycleBin),
                         FileIO.UICancelOption.DoNothing)
        End If
    End Sub

    Private Sub QlCtxProps(sender As MenuItem, e As EventArgs)
        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()
        OpenProps(sender.Parent.Tag, New MouseEventArgs(MouseButtons.Right, 1, MousePosition.X, MousePosition.Y, 0))
    End Sub

    Private Sub QlCtxNewFolder(sender As MenuItem, e As EventArgs)
        dBug.Print($"QlCtxNewFolder sender:{sender}")
        dBug.Print($"tag:    {sender?.Tag}")

        Dim rootFolder As String = sender.Tag.Substring(0, sender.Tag.TrimEnd("\").LastIndexOf("\") + 1)
        'If rootFolder.EndsWith("\") Then
        '    rootFolder = rootFolder.Substring(0, rootFolder.TrimEnd("\").LastIndexOf("\") + 1)
        'Else
        '    rootFolder = rootFolder.Substring(0, rootFolder.LastIndexOf("\") + 1)
        'End If
        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()
        CreateNewFolder(rootFolder)

    End Sub

    Private Sub QlCtxNewAlt(sender As MenuItem, e As EventArgs)
        dBug.Print($"newAlt: {sender.Text}")
        dBug.Print($"tag: {sender.Tag(1)}")
        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()
        Dim rootFolder As String = sender.Tag(1)
        rootFolder = rootFolder.Substring(0, rootFolder.TrimEnd("\").LastIndexOf("\") + 1)
        Try
            CreateShortCut(New ToolStripMenuItem(sender.Text) With {.Tag = {sender.Tag(0), rootFolder}}, Nothing)
        Catch ex As Exception
            If ex.Message <> "Abort" Then Throw
        End Try
    End Sub

    Private ReadOnly folderHbm As IntPtr = folderIcon.GetHbitmap(Color.Black)
    Private ReadOnly plusHbm As IntPtr = New Bitmap(My.Resources.Add, New Size(16, 16)).GetHbitmap(Color.Black)
    Private ShieldHbm As IntPtr = IntPtr.Zero


    'Dim QlCtxIsOpen As Boolean = False 'to handle glitch in contextmenu when moving astonia window
    Dim QlCtxNewMenu As New MenuItem
    Dim QlCtxViewMenu As New MenuItem
    Dim QlCtxMenu As New ContextMenu

    Private Function executableItems(col As IEnumerable(Of ToolStripMenuItem)) As List(Of ToolStripMenuItem)
        Return col.Where(Function(itm) itm.Visible AndAlso TypeOf itm.Tag Is QLInfo AndAlso Not itm.HasDropDownItems).ToList
    End Function
    Friend Sub ShowQLContextMenu(sender As ToolStripMenuItem)

        Dim qli As QLInfo = CType(sender.Tag, QLInfo)

        DestroyMenu(QlCtxMenu.Handle) ' manual destroy old since we recreate everytime, might not be needed if we dispose
        QlCtxMenu.Dispose()           ' but better to err on the side of caution and do it anyways.
        DestroyMenu(QlCtxNewMenu.Handle)
        QlCtxNewMenu.Dispose()

        clipBoardInfo = GetClipboardFilesAndAction()

        Dim path As String = qli.path

        Dim pasteItem = New MenuItem("Paste", AddressOf ClipAction) With {.Tag = New MenuTag With {.path = path, .action = "Paste"}}
        Dim pasteLinkItem = New MenuItem("Paste Shortcut", AddressOf ClipAction) With {.Tag = New MenuTag With {.path = path, .action = "PasteLink"}}
        Dim undoItem = New MenuItem("Undo", AddressOf UndoRedoClick) With {.Tag = New MenuTag With {.action = "Undo"}}
        Dim redoItem = New MenuItem("Redo", AddressOf UndoRedoClick) With {.Tag = New MenuTag With {.action = "Redo"}}

        Dim newFolderItem As New MenuItem("Folder", AddressOf QlCtxNewFolder)
        QlCtxNewMenu = New MenuItem($"New", {
                                             newFolderItem,
                                             New MenuItem("-")})

        QlCtxViewMenu = New MenuItem("View",
                                     {New MenuItem("Show Hidden", AddressOf showhidden) With {.Checked = My.Settings.QLShowHidden OrElse ctrlshift_pressed},
                                     New MenuItem("-"), New MenuItem("Settings / QL", AddressOf openSettingsQL)})

        Dim purgeList As New List(Of IntPtr)

        If sender.Enabled = False AndAlso sender.Text = "(Empty)" Then

            QlCtxMenu = New ContextMenu({New MenuItem("(Empty)") With {.DefaultItem = True, .Enabled = False},
                                        New MenuItem("-"), QlCtxViewMenu, New MenuItem("-"),
                                        pasteItem, pasteLinkItem, undoItem, redoItem,
                                        New MenuItem("-"),
                                        QlCtxNewMenu})

            Dim MenuItems As IEnumerable(Of MenuItem) = QlCtxMenu.MenuItems.Cast(Of MenuItem).ToList

            ExplorerUndoRedoHelper.InspectExplorerMenu(undoItem.Visible, redoItem.Visible, undoItem.Text, redoItem.Text)

            Dim pastehbm As IntPtr
            Dim pasteShortcutHbm As IntPtr

            If clipBoardInfo.Files?.Count > 0 Then
                pasteItem.Enabled = True

                pasteLinkItem.Visible = clipBoardInfo.Action.HasFlag(DragDropEffects.Link)

                If clipBoardInfo.Files.Count = 1 Then
                    If (IO.File.Exists(clipBoardInfo.Files(0)) OrElse IO.Directory.Exists(clipBoardInfo.Files(0))) Then

                        Dim nm As String = IO.Path.GetFileName(clipBoardInfo.Files(0))
                        If String.IsNullOrEmpty(nm) Then nm = clipBoardInfo.Files(0)
                        If hideExt.Contains(IO.Path.GetExtension(nm)) Then
                            nm = IO.Path.GetFileNameWithoutExtension(nm)
                        End If

                        pasteItem.Text = $"{If(clipBoardInfo.Action.HasFlag(DragDropEffects.Move), "Move", "Paste")} ""{nm.CapWithEllipsis(16)}"""
                        pasteLinkItem.Text = "Paste Shortcut"

                        If nm.Length > 16 Then
                            Dim tag As MenuTag = CType(pasteItem.Tag, MenuTag)
                            tag.tooltip = nm
                            pasteItem.Tag = tag
                        End If

                        'Dim ico As Bitmap = GetIconFromCache(New QLInfo With {.path = clipBoardInfo.Files(0)})

                        Dim ico As Bitmap = GetIconFromFile(clipBoardInfo.Files(0), False, True) 'cannot go async here. updating bitmaps after menu has been show is all kinds of wonky. todo preload icon on clipchange

                        Dim shortcuttedIcon As Bitmap = ico.addOverlay(My.Resources.shortcutOverlay)

                        If clipBoardInfo.Files(0).ToLower.EndsWith(".lnk") Then
                            ico = shortcuttedIcon
                            pasteLinkItem.Visible = False
                        End If

                        pastehbm = ico.GetHbitmap(Color.Black)
                        pasteShortcutHbm = shortcuttedIcon.GetHbitmap(Color.Black)

                        purgeList.Add(pastehbm)
                        purgeList.Add(pasteShortcutHbm)

                        Dim cmdpos As Integer = MenuItems.TakeWhile(Function(m) m.Handle <> pasteItem.Handle).Count(Function(it) it.Visible)

                        SetMenuItemBitmaps(QlCtxMenu.Handle, cmdpos, MF_BYPOSITION, pastehbm, Nothing)

                        If pasteLinkItem.Visible Then SetMenuItemBitmaps(QlCtxMenu.Handle, cmdpos + 1, MF_BYPOSITION, pasteShortcutHbm, Nothing)

                    Else
                        pasteItem.Enabled = False
                        pasteLinkItem.Visible = False
                    End If
                Else 'more than 1 file/dir.

                    pasteItem.Text = $"{If(clipBoardInfo.Action.HasFlag(DragDropEffects.Move), "Move", "Paste")} Multiple ({clipBoardInfo.Files?.Count})"

                    Dim tag As MenuTag = pasteItem.Tag
                    Dim idx = 0
                    Dim sb As New Text.StringBuilder
                    For Each clippath As String In clipBoardInfo.Files
                        sb.AppendLine(IO.Path.GetFileName(clippath) & If(IO.Directory.Exists(clippath), "\", ""))
                        idx += 1
                        If idx >= 5 Then
                            sb.AppendLine($"<and {clipBoardInfo.Files.Count - idx} more>")
                            Exit For
                        End If
                    Next
                    tag.tooltip = sb.ToString
                    pasteItem.Tag = tag

                    pasteLinkItem.Text = "Paste Shortcuts"

                    pastehbm = My.Resources.multiPaste.GetHbitmap(Color.Black)
                    pasteShortcutHbm = multipasteBitmapOverlay.GetHbitmap(Color.Black)

                    purgeList.Add(pastehbm)
                    purgeList.Add(pasteShortcutHbm)

                    Dim cmdpos As Integer = MenuItems.TakeWhile(Function(m) m.Handle <> pasteItem.Handle).Count(Function(it) it.Visible)

                    SetMenuItemBitmaps(QlCtxMenu.Handle, cmdpos, MF_BYPOSITION, pastehbm, Nothing)

                    If pasteLinkItem.Visible Then SetMenuItemBitmaps(QlCtxMenu.Handle, cmdpos + 1, MF_BYPOSITION, pasteShortcutHbm, Nothing)

                    'DestroyIcon(ico.Handle)
                End If

            Else
                pasteItem.Enabled = False
                pasteLinkItem.Visible = False
            End If

            newFolderItem.Tag = path

            Dim QlCtxNewMenuStaticItemsCount As Integer = QlCtxNewMenu.MenuItems.Count

            'dynamically add menuitems
            Dim aplist As List(Of AstoniaProcess) = AstoniaProcess.Enumerate(blackList).OrderBy(Function(ap) ap.UserName).ToList
            For Each ap As AstoniaProcess In aplist
                QlCtxNewMenu.MenuItems.Add(New MenuItem(ap.UserName, AddressOf QlCtxNewAlt) With {.Tag = {ap, path}})
            Next
            If aplist.Count = 0 Then
                QlCtxNewMenu.MenuItems.Add(New MenuItem("(None)") With {.Enabled = False})
            ElseIf aplist.Count >= 2 Then
                QlCtxNewMenu.MenuItems.Add(New MenuItem("-"))
                Dim AddAllItem = New MenuItem("Add All", AddressOf QlCtxAddAll) With {.Tag = path}
                QlCtxNewMenu.MenuItems.Add(AddAllItem)
                SetMenuItemBitmaps(QlCtxNewMenu.Handle, aplist.Count + 3, MF_BYPOSITION, plusHbm, Nothing)
            End If

            SetMenuItemBitmaps(QlCtxNewMenu.Handle, 0, MF_BYPOSITION, folderHbm, Nothing)
            SetMenuItemBitmaps(QlCtxMenu.Handle, MenuItems.Count(Function(it) it.Visible) - 1, MF_BYPOSITION, plusHbm, Nothing)

            Dim i = QlCtxNewMenuStaticItemsCount
            For Each item As MenuItem In QlCtxNewMenu.MenuItems.OfType(Of MenuItem).Skip(i).Where(Function(m) m.Tag IsNot Nothing AndAlso TypeOf (m.Tag) IsNot String)
                Dim althbm As IntPtr = New Bitmap(DirectCast(item.Tag(0), AstoniaProcess).GetIcon?.ToBitmap, New Size(16, 16)).GetHbitmap(Color.Black)
                purgeList.Add(althbm)
                SetMenuItemBitmaps(QlCtxNewMenu.Handle, i, MF_BYPOSITION, althbm, Nothing)
                i += 1
            Next
            QLCtxMenuOpenedOn = sender
            TrackPopupMenuEx(QlCtxMenu.Handle, TPM_RECURSE, MousePosition.X, MousePosition.Y, ScalaHandle, IntPtr.Zero)
        Else

            Dim rcDrop As RECT
            Dim rcCurr As RECT
            Dim DropIsLeft As Boolean
            If sender.HasDropDownItems Then
                Dim paren = If(TryCast(sender.GetCurrentParent(), ToolStripDropDown)?.Handle, IntPtr.Zero)
                GetWindowRect(paren, rcCurr)
                GetWindowRect(sender.DropDown.Handle, rcDrop)
                DropIsLeft = rcDrop.left < rcCurr.left
            End If

            Dim OpenItem = New MenuItem("Open", AddressOf QlCtxOpen) With {.DefaultItem = True}
            Dim RunAsAdminItem = New MenuItem("Run As Admin", AddressOf QlCtxOpenAsAdmin)
            Dim cutItem = New MenuItem("Cut", AddressOf ClipAction) With {.Tag = New MenuTag With {.path = path, .action = "Cut"}}
            Dim copyItem = New MenuItem("Copy", AddressOf ClipAction) With {.Tag = New MenuTag With {.path = path, .action = "Copy"}}
            'Dim pasteItem = New MenuItem("Paste", AddressOf ClipAction) With {.Tag = New MenuTag With {.path = path, .action = "Paste"}}
            'Dim pasteLinkItem = New MenuItem("Paste Shortcut", AddressOf ClipAction) With {.Tag = New MenuTag With {.path = path, .action = "PasteLink"}}

            'Dim undoItem = New MenuItem("Undo", AddressOf UndoRedoClick) With {.Tag = New MenuTag With {.action = "Undo"}}
            'Dim redoItem = New MenuItem("Redo", AddressOf UndoRedoClick) With {.Tag = New MenuTag With {.action = "Redo"}}

            Dim executableSubItems = executableItems(sender.DropDownItems.OfType(Of ToolStripMenuItem))
            Dim openallTag As New MenuTag
            openallTag.tooltip = String.Join(vbCrLf, executableSubItems.Take(10).Select(Of String)(Function(it) CType(it.Tag, QLInfo).name))
            If executableSubItems.Count > 10 Then openallTag.tooltip &= $"{vbCrLf}<And {executableSubItems.Count - 10} More>"

#If Not DEBUG Then
            QlCtxMenu = New ContextMenu({
            OpenItem,
            RunAsAdminItem,
                New MenuItem(If(DropIsLeft, $"<--    Open All ({executableSubItems.Count})", $"Open All ({executableSubItems.Count}){vbTab}-->"), AddressOf QlCtxOpenAll) With {
                            .Visible = (path.EndsWith("\") OrElse (My.Settings.QLResolveLnk AndAlso path.ToLower.EndsWith(".lnk"))) AndAlso
                                        executableSubItems.Count > 0,
                            .Tag = openallTag},
                New MenuItem("-"), QlCtxViewMenu, New MenuItem("-"),
            cutItem, copyItem, pasteItem, pasteLinkItem, undoItem, redoItem,
                New MenuItem("-"),
                New MenuItem("Delete", AddressOf QlCtxDelete),
                New MenuItem("Rename", AddressOf QlCtxRename),
                New MenuItem("-"),
                New MenuItem("Properties", AddressOf QlCtxProps),
                New MenuItem("-"),
            QlCtxNewMenu})
#Else
            QlCtxMenu = New ContextMenu({
                OpenItem, RunAsAdminItem,
                New MenuItem(If(DropIsLeft, $"<--    Open All ({executableSubItems.Count})", $"Open All ({executableSubItems.Count}){vbTab}-->"), AddressOf QlCtxOpenAll) With {
                            .Visible = (path.EndsWith("\") OrElse (My.Settings.QLResolveLnk AndAlso path.ToLower.EndsWith(".lnk"))) AndAlso
                                        executableSubItems.Count > 0,
                            .Tag = openallTag},
                New MenuItem("-"), QlCtxViewMenu, New MenuItem("-"),
                cutItem, copyItem, pasteItem, pasteLinkItem, undoItem, redoItem,
                New MenuItem("-"),
                New MenuItem("Delete", AddressOf QlCtxDelete),
                New MenuItem("Rename", AddressOf QlCtxRename),
                New MenuItem("-"),
                New MenuItem("Properties", AddressOf QlCtxProps),
                New MenuItem("-"),
                New MenuItem("Dump Info", AddressOf dBug.dumpItemInfo),
                New MenuItem("-"),
            QlCtxNewMenu})
#End If

            Dim MenuItems As IEnumerable(Of MenuItem) = QlCtxMenu.MenuItems.Cast(Of MenuItem).ToList

            RunAsAdminItem.Visible = My.Computer.Keyboard.ShiftKeyDown AndAlso Not sender.HasDropDownItems AndAlso Not RunningAsAdmin 'Not My.User.IsInRole(ApplicationServices.BuiltInRole.Administrator)

            ExplorerUndoRedoHelper.InspectExplorerMenu(undoItem.Visible, redoItem.Visible, undoItem.Text, redoItem.Text)

            Try
                Dim lowPath As String = qli.path.ToLowerInvariant
                Dim ext As String = IO.Path.GetExtension(lowPath)
                If Not {".exe", ".bat", ".cmd", ".msi", ".lnk"}.Contains(ext) Then
                    RunAsAdminItem.Enabled = False
                    RunAsAdminItem.Tag = New MenuTag With {.tooltip = $"Cannot Run a {ext} file as Administrator."}
                End If
                If lowPath.EndsWith(".lnk") Then
                    Dim sli As New ShellLinkInfo(qli.path)
                    If String.IsNullOrWhiteSpace(sli.TargetPath) Then
                        RunAsAdminItem.Enabled = False
                        RunAsAdminItem.Tag = New MenuTag With {.tooltip = $"Cannot Run this Link as Administrator.{vbCrLf}It is Not Pointing Directly to an Executable."}
                    End If
                End If
            Catch ex As Exception

            End Try

            Dim pastehbm As IntPtr
            Dim pasteShortcutHbm As IntPtr

            'Dim purgeList As New List(Of IntPtr)

            If clipBoardInfo.Files?.Count > 0 Then
                pasteItem.Enabled = True

                pasteLinkItem.Visible = clipBoardInfo.Action.HasFlag(DragDropEffects.Link)

                If clipBoardInfo.Files.Count = 1 Then
                    If (IO.File.Exists(clipBoardInfo.Files(0)) OrElse IO.Directory.Exists(clipBoardInfo.Files(0))) Then

                        Dim nm As String = IO.Path.GetFileName(clipBoardInfo.Files(0))
                        If String.IsNullOrEmpty(nm) Then nm = clipBoardInfo.Files(0)
                        If hideExt.Contains(IO.Path.GetExtension(nm)) Then
                            nm = IO.Path.GetFileNameWithoutExtension(nm)
                        End If

                        pasteItem.Text = $"{If(clipBoardInfo.Action.HasFlag(DragDropEffects.Move), "Move", "Paste")} ""{nm.CapWithEllipsis(16)}"""
                        pasteLinkItem.Text = "Paste Shortcut"

                        If nm.Length > 16 Then
                            Dim tag As MenuTag = CType(pasteItem.Tag, MenuTag)
                            tag.tooltip = nm
                            pasteItem.Tag = tag
                        End If

                        'Dim ico As Bitmap = GetIconFromCache(New QLInfo With {.path = clipBoardInfo.Files(0)})

                        Dim ico As Bitmap = GetIconFromFile(clipBoardInfo.Files(0), False, True) 'cannot go async here. updating bitmaps after menu has been show is all kinds of wonky. todo preload icon on clipchange

                        Dim shortcuttedIcon As Bitmap = ico.addOverlay(My.Resources.shortcutOverlay)

                        If clipBoardInfo.Files(0).ToLower.EndsWith(".lnk") Then
                            ico = shortcuttedIcon
                            pasteLinkItem.Visible = False
                        End If

                        pastehbm = ico.GetHbitmap(Color.Black)
                        pasteShortcutHbm = shortcuttedIcon.GetHbitmap(Color.Black)

                        purgeList.Add(pastehbm)
                        purgeList.Add(pasteShortcutHbm)

                        Dim cmdpos As Integer = MenuItems.TakeWhile(Function(m) m.Handle <> pasteItem.Handle).Count(Function(it) it.Visible)

                        SetMenuItemBitmaps(QlCtxMenu.Handle, cmdpos, MF_BYPOSITION, pastehbm, Nothing)

                        If pasteLinkItem.Visible Then SetMenuItemBitmaps(QlCtxMenu.Handle, cmdpos + 1, MF_BYPOSITION, pasteShortcutHbm, Nothing)

                    Else
                        pasteItem.Enabled = False
                        pasteLinkItem.Visible = False
                    End If
                Else 'more than 1 file/dir.

                    pasteItem.Text = $"{If(clipBoardInfo.Action.HasFlag(DragDropEffects.Move), "Move", "Paste")} Multiple ({clipBoardInfo.Files?.Count})"

                    Dim tag As MenuTag = pasteItem.Tag
                    Dim idx = 0
                    Dim sb As New Text.StringBuilder
                    For Each clippath As String In clipBoardInfo.Files
                        sb.AppendLine(IO.Path.GetFileName(clippath) & If(IO.Directory.Exists(clippath), "\", ""))
                        idx += 1
                        If idx >= 5 Then
                            sb.AppendLine($"<and {clipBoardInfo.Files.Count - idx} more>")
                            Exit For
                        End If
                    Next
                    tag.tooltip = sb.ToString
                    pasteItem.Tag = tag

                    pasteLinkItem.Text = "Paste Shortcuts"

                    pastehbm = My.Resources.multiPaste.GetHbitmap(Color.Black)
                    pasteShortcutHbm = multipasteBitmapOverlay.GetHbitmap(Color.Black)

                    purgeList.Add(pastehbm)
                    purgeList.Add(pasteShortcutHbm)

                    Dim cmdpos As Integer = MenuItems.TakeWhile(Function(m) m.Handle <> pasteItem.Handle).Count(Function(it) it.Visible)

                    SetMenuItemBitmaps(QlCtxMenu.Handle, cmdpos, MF_BYPOSITION, pastehbm, Nothing)

                    If pasteLinkItem.Visible Then SetMenuItemBitmaps(QlCtxMenu.Handle, cmdpos + 1, MF_BYPOSITION, pasteShortcutHbm, Nothing)

                    'DestroyIcon(ico.Handle)
                End If

            Else
                pasteItem.Enabled = False
                pasteLinkItem.Visible = False
            End If

            Dim name As String = qli.name

            QlCtxMenu.Tag = sender

            'this in conjunction with paintevent handles sender getting unselected when opening contextmenu
            'QLMenuItem_Paint
            sender.Select()
            QLCtxMenuOpenedOn = sender

            newFolderItem.Tag = path

            Dim QlCtxNewMenuStaticItemsCount As Integer = QlCtxNewMenu.MenuItems.Count

            'dynamically add menuitems
            Dim aplist As List(Of AstoniaProcess) = AstoniaProcess.Enumerate(blackList).OrderBy(Function(ap) ap.UserName).ToList
            For Each ap As AstoniaProcess In aplist
                QlCtxNewMenu.MenuItems.Add(New MenuItem(ap.UserName, AddressOf QlCtxNewAlt) With {.Tag = {ap, path}})
            Next
            If aplist.Count = 0 Then
                QlCtxNewMenu.MenuItems.Add(New MenuItem("(None)") With {.Enabled = False})
            ElseIf aplist.Count >= 2 Then
                QlCtxNewMenu.MenuItems.Add(New MenuItem("-"))
                Dim AddAllItem = New MenuItem("Add All", AddressOf QlCtxAddAll) With {.Tag = path}
                QlCtxNewMenu.MenuItems.Add(AddAllItem)
                SetMenuItemBitmaps(QlCtxNewMenu.Handle, aplist.Count + 3, MF_BYPOSITION, plusHbm, Nothing)
            End If

            'ModifyMenuW(QlCtxMenu.Handle, 0, MF_BYPOSITION, GetMenuItemID(QlCtxMenu.Handle, 0), $"{name.CapWithEllipsis(25)}")
            OpenItem.Text = name.Replace("&", "&&").CapWithEllipsis(25)

            If name.Length > 25 Then
                OpenItem.Tag = New MenuTag With {.tooltip = name}
            End If

            Dim hbm = IntPtr.Zero
            If sender.Image IsNot Nothing Then
                hbm = New Bitmap(GetSetIconFromCache(sender.Tag, small:=True), New Size(16, 16)).GetHbitmap(Color.Black)
                SetMenuItemBitmaps(QlCtxMenu.Handle, 0, MF_BYPOSITION, hbm, Nothing)
            End If
            If RunAsAdminItem.Visible AndAlso RunAsAdminItem.Enabled Then
                If ShieldHbm = IntPtr.Zero Then
                    Dim hIcon As IntPtr = LoadImage(IntPtr.Zero, "#106", 1, 16, 16, 0)
                    If hIcon <> IntPtr.Zero Then
                        Dim ico As Icon = Icon.FromHandle(hIcon)
                        Dim bmp As Bitmap = ico.ToBitmap()
                        ShieldHbm = bmp.GetHbitmap(Color.Black)
                        DestroyIcon(hIcon)
                    End If
                End If
                If ShieldHbm <> IntPtr.Zero Then
                    SetMenuItemBitmaps(QlCtxMenu.Handle, 1, MF_BYPOSITION, ShieldHbm, IntPtr.Zero)
                End If
            End If

            SetMenuItemBitmaps(QlCtxNewMenu.Handle, 0, MF_BYPOSITION, folderHbm, Nothing)
            SetMenuItemBitmaps(QlCtxMenu.Handle, MenuItems.Count(Function(it) it.Visible) - 1, MF_BYPOSITION, plusHbm, Nothing)

            Dim i = QlCtxNewMenuStaticItemsCount
            For Each item As MenuItem In QlCtxNewMenu.MenuItems.OfType(Of MenuItem).Skip(i).Where(Function(m) m.Tag IsNot Nothing AndAlso TypeOf (m.Tag) IsNot String)
                Dim althbm As IntPtr = New Bitmap(DirectCast(item.Tag(0), AstoniaProcess).GetIcon?.ToBitmap, New Size(16, 16)).GetHbitmap(Color.Black)
                purgeList.Add(althbm)
                SetMenuItemBitmaps(QlCtxNewMenu.Handle, i, MF_BYPOSITION, althbm, Nothing)
                i += 1
            Next
            dBug.Print($"purgeList.Count {purgeList.Count}")

            'MenuToolTip.InitializeTooltip(sender.Owner.Handle)
            CustomToolTip.InitializeTooltip()

            For Each item As MenuItem In QlCtxMenu.MenuItems
                ' Skip separators
                If item.Text = "-" Then Continue For

                ' Show tooltip when item is selected
                AddHandler item.Select, Sub(it As MenuItem, ev As EventArgs)

                                            Debug.Print("select menuitem")

                                            ' Find the popup menu window
                                            'Dim hwndMenu = FindWindow("#32768", Nothing) 'todo replace with enumwnd and a check for owner as scalahandle/scalaPid?
                                            Dim hwndMenu As IntPtr = IntPtr.Zero
                                            EnumThreadWindows(ScalaThreadId, Function(hWnd, lParam)
                                                                                 If Not IsWindowVisible(hWnd) Then Return True
                                                                                 If GetWindowClass(hWnd) = "#32768" Then
                                                                                     hwndMenu = hWnd
                                                                                     Return False ' stop enumeration
                                                                                 End If
                                                                                 Return True
                                                                             End Function, IntPtr.Zero)
                                            If hwndMenu = IntPtr.Zero Then
                                                dBug.Print("Menu window not found.")
                                                Exit Sub
                                            End If

                                            Dim text As String = "" 'tooltips with empty text are not shown
                                            If TypeOf it.Tag Is MenuTag Then
                                                text = CType(it.Tag, MenuTag).tooltip
                                            End If

                                            ' Find highlight rect
                                            Dim hMenu = QlCtxMenu.Handle
                                            Dim rc As RECT
                                            For i = 0 To GetMenuItemCount(hMenu) - 1
                                                Dim state = GetMenuState(hMenu, i, MF_BYPOSITION)
                                                If (state And MF_HILITE) <> 0 Then
                                                    GetMenuItemRect(IntPtr.Zero, hMenu, i, rc)
                                                    Exit For
                                                End If
                                            Next
                                            If it Is pasteItem Then
                                                CustomToolTip.ShowTooltipWithDelay(text, hwndMenu, rc, positionCallback:=Function() New Point(rc.left + 65, rc.top + If(clipBoardInfo.Files.Count = 1, 1, 35)))
                                            Else
                                                CustomToolTip.ShowTooltipWithDelay(text, hwndMenu, rc)
                                            End If

                                        End Sub

            Next

            If sender.HasDropDownItems Then

                tpmParam.rcExclude = rcDrop
                If Not DropIsLeft Then
                    tpmParam.rcExclude.right = Integer.MaxValue
                Else
                    tpmParam.rcExclude.left = -Integer.MaxValue
                End If
            Else
                tpmParam.rcExclude = New RECT
            End If
            TrackPopupMenuEx(QlCtxMenu.Handle, TPM_RECURSE, MousePosition.X, MousePosition.Y, ScalaHandle, tpmParam)

            CustomToolTip.HideTooltip()

            'sender.BackColor = Color.Transparent

            'free up recources
            DeleteObject(hbm)

        End If

        For Each item As IntPtr In purgeList
            DeleteObject(item)
        Next
        QLCtxMenuOpenedOn = Nothing
    End Sub

    Private Sub openSettingsQL(sender As Object, e As EventArgs)
        FrmSettings.Tag = FrmSettings.TabQL
        FrmSettings.Show()
        FrmSettings.tbcSettings.SelectedTab = FrmSettings.TabQL
    End Sub

    Private Sub showhidden(sender As MenuItem, e As EventArgs)
        If sender.Checked Then
            My.Settings.QLShowHidden = False
            ctrlshift_pressed = False
            SetHiddenRecurse(cmsQuickLaunch.Items)
        Else
            My.Settings.QLShowHidden = True
            SetVisRecurse(cmsQuickLaunch.Items)
        End If
    End Sub

    Private Sub QL_MouseDown(sender As ToolStripMenuItem, e As MouseEventArgs) 'Handles cmsQuickLaunch.mousedown
        Dim qli As QLInfo = CType(sender.Tag, QLInfo)
        Application.DoEvents()
        If e.Button = MouseButtons.Right Then

            dBug.Print("QL_MouseDown")

            ShowQLContextMenu(sender)

        ElseIf e.Button = MouseButtons.Left AndAlso Not qli.path.EndsWith("\") AndAlso Not (My.Settings.QLResolveLnk AndAlso qli.path.ToLower.EndsWith(".lnk") AndAlso qli.target.EndsWith("\"c)) Then 'do not process click on dirs as they are handled by doubleclick
            dBug.Print($"clicked Not a dir {My.Settings.QLResolveLnk} {CType(sender.Tag, QLInfo).target}")
            Task.Run(Sub() OpenLnk(sender, e))
            'cmsQuickLaunch.Close(ToolStripDropDownCloseReason.ItemClicked)
        End If
    End Sub

    Private Sub UndoRedoClick(sender As Object, e As EventArgs)
        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()
        ExplorerUndoRedoHelper.InspectExplorerMenu(execute:=CType(CType(sender, MenuItem).Tag, MenuTag).action)
    End Sub

    Dim tpmParam As New TPMPARAMS With {.cbSize = Marshal.SizeOf(Of TPMPARAMS)}
    Private Sub ClipAction(sender As Object, e As EventArgs)
        Dim tgt As String = sender.tag.path.TrimEnd("\"c)
        Dim act As String = sender.tag.action

        If {"Paste", "PasteLink"}.Contains(act) Then
            CloseOtherDropDowns(cmsQuickLaunch.Items)
            cmsQuickLaunch.Close()
            tgt = IO.Path.GetDirectoryName(tgt) & "\"
            'CloseOtherDropDowns(cmsQuickLaunch.Items)
            'cmsQuickLaunch.Close()
            Task.Run(action:=Async Sub()
                                 Dim watch As Stopwatch = Stopwatch.StartNew()
                                 Dim hndl As IntPtr = IntPtr.Zero

                                 Dim found As Boolean = False
                                 Dim wndProc As EnumWindowsProc = Function(hwnd, lParam)
                                                                      If GetWindowClass(hwnd) = "OperationStatusWindow" Then
                                                                          If String.Equals(getExeName(hwnd), "Explorer", StringComparison.OrdinalIgnoreCase) Then
                                                                              hndl = hwnd
                                                                              found = True
                                                                              Return False ' stop enumeration
                                                                          End If
                                                                      End If
                                                                      Return True ' continue enumeration
                                                                  End Function

                                 While watch.ElapsedMilliseconds < 5000 AndAlso Not found
                                     EnumWindows(wndProc, IntPtr.Zero)
                                     If found Then Exit While
                                     Await Task.Delay(50)
                                 End While
                                 If hndl = IntPtr.Zero Then Exit Sub
                                 dBug.Print($"enumwindow {hndl} ""{GetWindowText(hndl)}""")
                                 SetWindowPos(hndl, If(My.Settings.topmost, SWP_HWND.TOPMOST, SWP_HWND.TOP), 0, 0, 0, 0, SetWindowPosFlags.IgnoreResize Or SetWindowPosFlags.IgnoreMove)
                                 'SetWindowLong(hndl, GWL_HWNDPARENT, ScalaHandle)
                                 'AttachThreadInput(ScalaThreadId, GetWindowThreadProcessId(hndl, Nothing), False)
                                 'If My.Settings.topmost Then SetWindowPos(hndl, SWP_HWND.TOPMOST, 0, 0, 0, 0, SetWindowPosFlags.IgnoreResize Or SetWindowPosFlags.IgnoreMove)
                                 watch.Stop()
                             End Sub)
        End If

        dBug.Print($"Clipaction {act} ""{tgt}""")

        If act = "PasteLink" Then
            InvokeExplorerVerb(tgt, act, ScalaHandle)
        Else
            SystemUtility.ExplorerVerbDispatch(tgt, act)
        End If
        If {"Copy", "Cut"}.Contains(act) Then

            'ShellClipboardHelper.CopyOrCutItem(tgt, act, ScalaHandle)

            pasteTSItem.Tag = New MenuTag With {.path = IO.Path.Combine(tgt, "Empty"), .action = "Paste"}
            pasteLinkTSItem.Tag = New MenuTag With {.path = IO.Path.Combine(tgt, "Empty"), .action = "PasteLink"}

            If Not (IO.File.Exists(tgt) OrElse IO.Directory.Exists(tgt)) Then
                Debug.Print("file/dir missing")
                PasteSep.Visible = False
                pasteTSItem.Visible = False
                pasteLinkTSItem.Visible = False
            Else
                Dim nm As String = IO.Path.GetFileName(tgt.TrimEnd("\"c))
                If String.IsNullOrEmpty(nm) Then nm = tgt
                If hideExt.Contains(IO.Path.GetExtension(nm)) Then
                    nm = IO.Path.GetFileNameWithoutExtension(nm)
                End If
                pasteTSItem.Text = $"{If(act = "Cut", "Move", "Paste")} ""{nm.CapWithEllipsis(16)}"""
                If nm.Length > 16 Then
                    pasteTSItem.ToolTipText = nm
                Else
                    pasteTSItem.ToolTipText = String.Empty
                End If

                If tgt.ToLower.EndsWith(".lnk") Then
                    pasteLinkTSItem.Visible = False
                Else
                    pasteLinkTSItem.Text = "Paste Shortcut"
                End If

                Task.Run(Sub()
                             Dim img = GetIconFromFile(tgt, False, True)
                             Me.Invoke(Sub()
                                           pasteTSItem.Image = img
                                           If tgt.ToLower.EndsWith(".lnk") Then
                                               pasteTSItem.Image = img.addOverlay(My.Resources.shortcutOverlay)
                                           Else
                                               pasteLinkTSItem.Image = img.addOverlay(My.Resources.shortcutOverlay)
                                           End If
                                       End Sub)
                         End Sub)
            End If
        End If
    End Sub

    Private Sub UpdateMenuChecks(menu As ToolStripItemCollection, itemSet As HashSet(Of String))
        For Each menuItm As ToolStripMenuItem In menu.OfType(Of ToolStripMenuItem).Where(Function(mi) TypeOf mi.Tag Is QLInfo)
            menuItm.Checked = itemSet.Contains(menuItm.Tag?.path.TrimEnd("\"c))
            menuItm.Invalidate() ')imageRect)
            If menuItm.DropDown?.Visible AndAlso menuItm.HasDropDownItems Then
                UpdateMenuChecks(menuItm.DropDownItems, itemSet)
            End If
        Next
    End Sub

    Dim restartCM As ContextMenu = New ContextMenu({New MenuItem("Restart w/o Closing", AddressOf restartWoClosing)})

    Private Sub restartWoClosing(sender As MenuItem, e As EventArgs)
        dBug.Print("Restart w/o Closing")
        dBug.Print($"parent: {sender.Parent}")
        dBug.Print($"tag: {sender.Parent.Tag}")
        'get owneritem?

        CType(sender.Parent.Tag, AstoniaProcess).restart(False)

    End Sub

    Dim restartBitmapInstalled As Boolean = False
    Private Sub restart_Mousedown(sender As ToolStripMenuItem, e As MouseEventArgs) Handles ReLaunchToolStripMenuItem.MouseDown
        If e.Button.HasFlag(MouseButtons.Right) Then

            If Not restartBitmapInstalled Then

                Using bmp As Bitmap = New Bitmap(My.Resources.Sync, New Size(16, 16))
                    Dim restartHbm As IntPtr = bmp.GetHbitmap(Color.Black)
                    SetMenuItemBitmaps(restartCM.Handle, 0, MF_BYPOSITION, restartHbm, Nothing)
                    ' The HBITMAP handle is created once and used for the lifetime of the app.
                    ' It is intentionally not released, as the OS will clean up GDI resources on process exit.
                    ' Releasing it here will make it not show up in menu.
                End Using

                restartBitmapInstalled = True

            End If

            sender.Select()
            sender.BackColor = Color.FromArgb(&HFFB5D7F3) 'this to fix a glitch where sender gets unselected
            restartCM.Tag = sender.Tag
            TrackPopupMenuEx(restartCM.Handle, TPM_RECURSE Or TPM_RIGHTBUTTON, MousePosition.X, MousePosition.Y, ScalaHandle, IntPtr.Zero)
            sender.BackColor = Color.Transparent

            cmsAlt.Close()

        End If
    End Sub

    Private Sub OpenProps(ByVal sender As ToolStripMenuItem, ByVal e As MouseEventArgs) 'Handles smenu.MouseUp, item.MouseUp
        dBug.Print($"OpenProps {sender.Tag} {sender.GetType}")
        If e.Button = MouseButtons.Right Then
            Dim pth As String = CType(sender.Tag, QLInfo).path.TrimEnd("\")
            Dim sei As New SHELLEXECUTEINFO With {
               .cbSize = System.Runtime.InteropServices.Marshal.SizeOf(GetType(SHELLEXECUTEINFO)),
               .lpVerb = "properties",
               .lpFile = pth,
               .nShow = SW_SHOW,
               .fMask = SEE_MASK_INVOKEIDLIST,
               .hwnd = ScalaHandle
            }
            CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
            cmsQuickLaunch.Close()
            Task.Run(action:=Async Sub()
                                 ShellExecuteEx(sei) 'open properties
                                 'set properties to topmost
                                 Dim watch As Stopwatch = Stopwatch.StartNew()
                                 'Dim WindowName As String = pth.ToLower.Substring(pth.LastIndexOf("\") + 1).Replace(".url", "").Replace(".lnk", "") ' & " Properties"
                                 Dim itemName As String = IO.Path.GetFileName(pth)
                                 If hideExt.Contains(IO.Path.GetExtension(itemName).ToLower) Then itemName = IO.Path.GetFileNameWithoutExtension(itemName)

                                 Dim wn1 As String = itemName & " "
                                 Dim wn2 As String = " " & itemName

                                 Debug.Print($"wn: {itemName} {pth}")
                                 'findwindow ignores case
                                 Dim hndl As IntPtr = IntPtr.Zero
                                 While watch.ElapsedMilliseconds < 10000 AndAlso hndl = IntPtr.Zero
                                     Await Task.Delay(50)
                                     '    'todo replace with enumwnd so we can be locale agnostic
                                     '    hndl = FindWindow("#32770", WindowName)
                                     '    dBug.Print($"findwindow {hndl}")
                                     '    If hndl <> IntPtr.Zero Then Exit While

                                     EnumWindows(Function(hw As IntPtr, lparam As IntPtr)

                                                     If Not IsWindowVisible(hw) Then Return True
                                                     If Not IsWindowEnabled(hw) Then Return True

                                                     If GetWindowLong(hw, GWL_HWNDPARENT) = ScalaHandle Then Return True

                                                     Dim pid As Integer
                                                     GetWindowThreadProcessId(hw, pid)
                                                     If pid <> scalaPID Then Return True

                                                     If GetWindowClass(hw) <> "#32770" Then Return True

                                                     dBug.Print($"fwT: {GetWindowClass(hw)} ""{GetWindowText(hw)}""")

                                                     Dim title = GetWindowText(hw)
                                                     If Not (title.StartsWith(wn1) OrElse title.EndsWith(wn2)) Then Return True

                                                     Dim child = FindWindowEx(hw, IntPtr.Zero, "#32770", Nothing)
                                                     Dim foundNoWn As Boolean = True
                                                     EnumChildWindows(child, Function(c As IntPtr, l As IntPtr)
                                                                                 Debug.Print($"c ""{GetWindowText(c)}"" {GetWindowClass(c)}")
                                                                                 If GetWindowClass(c) = "Edit" Then
                                                                                     Dim tex = GetWindowText(c)
                                                                                     If tex = itemName Then
                                                                                         foundNoWn = False
                                                                                         Return False
                                                                                     End If
                                                                                 End If
                                                                                 Return True
                                                                             End Function, IntPtr.Zero)
                                                     If Not foundNoWn Then hndl = hw
                                                     Return hndl = IntPtr.Zero

                                                 End Function, IntPtr.Zero)

                                 End While

                                 SetWindowPos(hndl, If(My.Settings.topmost, SWP_HWND.TOPMOST, SWP_HWND.TOP), 0, 0, 0, 0, SetWindowPosFlags.IgnoreResize Or SetWindowPosFlags.IgnoreMove)
                                 SetWindowPos(ScalaHandle, hndl, 0, 0, 0, 0, SetWindowPosFlags.IgnoreResize Or SetWindowPosFlags.IgnoreMove)
                                 SetWindowLong(hndl, GWL_HWNDPARENT, ScalaHandle)
                                 If My.Settings.topmost Then SetWindowPos(hndl, SWP_HWND.TOPMOST, 0, 0, 0, 0, SetWindowPosFlags.IgnoreResize Or SetWindowPosFlags.IgnoreMove)
                                 watch.Stop()
                             End Sub)
        End If
    End Sub

    Private Sub DblClickDir(ByVal sender As ToolStripMenuItem, ByVal e As EventArgs) 'Handles smenu.DoubleClick
        CloseOtherDropDowns(cmsQuickLaunch.Items, Nothing)
        cmsQuickLaunch.Close()

        Dim qli As QLInfo = sender.Tag
        If qli.path.ToLower.EndsWith(".lnk") Then
            OpenLnk(sender, New MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0))
            Exit Sub
        End If

        Dim pp As New Process With {.StartInfo = New ProcessStartInfo With {.FileName = CType(sender.Tag, QLInfo).path}}

        Try
            pp.Start()
        Catch ex As Exception
            Debug.Print(ex.Message)
            'Debugger.Break()
        End Try
    End Sub

    Dim explorerPath As String = Environment.ExpandEnvironmentVariables("%windir%\explorer.exe").Trim.ToLowerInvariant()
    Private waitCursorTimer As Stopwatch
    Private Sub OpenLnk(ByVal sender As ToolStripItem, ByVal e As System.Windows.Forms.MouseEventArgs, Optional verb As String = "") 'handles item.MouseDown

        Dim qli = sender.Tag
        Dim pth As String = qli.path
        dBug.Print("openLnk: " & pth)
        If e Is Nothing Then Exit Sub
        If e.Button = MouseButtons.Right Then
            'OpenProps(sender, e)
            Exit Sub
        End If

        'Dim sli = New ShellLinkInfo(qli.path)
        'Dim result = sli.Resolve(1000UI << 16 And &H4UI) 'this doesn't yield desired results
        'dBug.Print($"resolvelink result {result}") 'result is 0 even for broken links
        'If Not String.IsNullOrEmpty(sli.TargetPath) AndAlso Not (IO.File.Exists(sli.LinkFile) AndAlso (IO.File.Exists(sli.TargetPath) OrElse IO.Directory.Exists(sli.TargetPath))) Then
        '    dBug.Print($"error lnk not found ""{sli.TargetPath}""")
        '    Exit Sub
        'End If
        Dim sli As New ShellLinkInfo(pth)
        'find broken explorer dialog and press ok
        If sli.PointsToDir AndAlso Not String.IsNullOrEmpty(sli.TargetPath) AndAlso Not IO.Directory.Exists(sli.TargetPath) Then
            EnumWindows(Function(hwnd As IntPtr, lParam As IntPtr)
                            If Not IsWindowVisible(hwnd) Then Return True
                            If GetWindowClass(hwnd) <> "#32770" Then Return True

                            Dim owner = GetWindowLong(hwnd, GWL_HWNDPARENT)
                            If owner = IntPtr.Zero Then Return True

                            Dim ownId As Integer
                            GetWindowThreadProcessId(owner, ownId)

                            If Not IsWindowEnabled(owner) AndAlso ProcessPath(ownId).ToLowerInvariant() = explorerPath AndAlso GetWindowClass(owner) = "CabinetWClass" Then
                                'find Ok button and press it
                                dBug.Print("childwinds")
                                Dim numbut As Integer = 0
                                Dim lastbut As IntPtr = IntPtr.Zero
                                EnumChildWindows(hwnd, Function(h As IntPtr, l As IntPtr)
                                                           dBug.Print($"{h} ""{GetWindowClass(h)}"" ""{GetWindowText(h)}""")
                                                           If GetWindowClass(h) = "Button" Then 'todo check windowtext for locale string IDOK
                                                               numbut += 1
                                                               lastbut = h
                                                           End If
                                                           Return True
                                                       End Function, IntPtr.Zero)
                                dBug.Print($"-- {numbut} --")
                                If numbut = 1 AndAlso lastbut <> IntPtr.Zero Then
                                    Dim tid = GetWindowThreadProcessId(hwnd, Nothing)
                                    AttachThreadInput(tid, GetCurrentThread(), True)
                                    SetForegroundWindow(hwnd)
                                    SetActiveWindow(hwnd)
                                    Threading.Thread.Sleep(50)
                                    SendMessage(lastbut, BM_CLICK, IntPtr.Zero, IntPtr.Zero)
                                    Threading.Thread.Sleep(50)
                                End If
                            End If

                            Return True
                        End Function, IntPtr.Zero)
        End If

        waitCursorTimer = Stopwatch.StartNew
        Me.Invoke(Sub()
                      Me.Cursor = Cursors.WaitCursor
                      setMenuCursor(cmsQuickLaunch, Cursors.WaitCursor)
                  End Sub)

        'Dim bat As String = "\AsInvoker.bat"
        'Dim tmpDir As String = IO.Path.Combine(FileIO.SpecialDirectories.Temp, "ScalA")

        'If Not FileIO.FileSystem.DirectoryExists(tmpDir) Then FileIO.FileSystem.CreateDirectory(tmpDir)
        'If Not FileIO.FileSystem.FileExists(tmpDir & bat) OrElse
        '   Not FileIO.FileSystem.GetFileInfo(tmpDir & bat).Length = My.Resources.AsInvoker.Length Then
        '    FileIO.FileSystem.WriteAllText(tmpDir & bat, My.Resources.AsInvoker, False, System.Text.Encoding.ASCII)
        'End If

        Dim pp As Process = New Process With {.StartInfo = New ProcessStartInfo With {.FileName = pth,
                                                                       .WorkingDirectory = System.IO.Path.GetDirectoryName(pth),
                                                                       .Verb = verb}}


        Try
            Environment.SetEnvironmentVariable("__COMPAT_LAYER", "RUNASINVOKER")
            pp.Start()
            MRU.Add(pth)
        Catch ex As Exception
            dBug.Print($"pp.start {ex.Message}")
        Finally
            Environment.SetEnvironmentVariable("__COMPAT_LAYER", Nothing)
            pp.Dispose()
            Task.Run(action:=Async Sub()
                                 Dim timout As Integer = 123
                                 Await Task.Delay(timout)
                                 If waitCursorTimer.ElapsedMilliseconds >= timout Then
                                     Me.BeginInvoke(Sub()
                                                        Cursor = Cursors.Arrow
                                                        setMenuCursor(cmsQuickLaunch, Cursors.Arrow)
                                                    End Sub)
                                 End If
                             End Sub)
        End Try

        'Exit Sub
        'hoist error dialogs to front/owned.
        If swErrorHoist?.ElapsedMilliseconds < 9000 Then
            swErrorHoist = Stopwatch.StartNew
        Else
            Task.Run(action:=Async Sub()
                                 swErrorHoist = Stopwatch.StartNew()
                                 Dim targetCmdPath As String = Environment.ExpandEnvironmentVariables("%windir%\system32\cmd.exe").Trim().ToLowerInvariant()

                                 Do
                                     Await Task.Delay(200)
                                     Dim hwndList As New List(Of IntPtr)
                                     Dim HideList As New List(Of IntPtr)
                                     Dim centList As New List(Of IntPtr)
                                     EnumWindows(Function(hwnd As IntPtr, lParam As IntPtr)

                                                     If Not IsWindowVisible(hwnd) Then Return True
                                                     If GetWindowClass(hwnd) <> "#32770" Then Return True

                                                     Dim owner As IntPtr = GetWindowLong(hwnd, GWL_HWNDPARENT)
                                                     If owner = IntPtr.Zero OrElse owner = ScalaHandle OrElse IsWindowEnabled(owner) Then Return True

                                                     Dim ownId As UInteger
                                                     GetWindowThreadProcessId(owner, ownId)

                                                     If ProcessPath(ownId).ToLowerInvariant() = explorerPath AndAlso GetWindowClass(owner) = "CabinetWClass" Then
                                                         If GetWindowClass(FindWindowEx(owner, IntPtr.Zero, Nothing, Nothing)) = "ShellTabWindowClass" Then
                                                             Debug.Print($"Hidelist add: {GetWindowText(owner)}")
                                                             HideList.Add(owner)
                                                             hwndList.Add(hwnd)
                                                             centList.Add(hwnd)
                                                         End If
                                                         Return True
                                                     End If

                                                     Dim parentpid As Integer = ownId
                                                     Dim rootPid As Integer = ownId
                                                     While parentpid <> -1 AndAlso parentpid <> 0 AndAlso swErrorHoist.ElapsedMilliseconds <= 10000
                                                         parentpid = GetParentPid(parentpid)
                                                         If parentpid <> -1 Then rootPid = parentpid
                                                         If rootPid = scalaPID Then Exit While
                                                     End While

                                                     If rootPid = scalaPID Then
                                                         If ProcessPath(ownId).ToLowerInvariant() = targetCmdPath Then
                                                             hwndList.Add(hwnd)
                                                         End If
                                                     End If

                                                     Return True
                                                 End Function, IntPtr.Zero)

                                     For Each hwn In hwndList
                                         SetWindowLong(hwn, GWL_HWNDPARENT, ScalaHandle)
                                         If My.Settings.topmost Then
                                             SetWindowPos(hwn, SWP_HWND.TOPMOST, -1, -1, -1, -1, SetWindowPosFlags.IgnoreMove Or SetWindowPosFlags.IgnoreResize)
                                         End If
                                         AllowSetForegroundWindow(ASFW_ANY)
                                         SetForegroundWindow(ScalaHandle)
                                     Next
                                     For Each hwn In HideList
                                         SetWindowLong(hwn, GWL_EXSTYLE, GetWindowLong(hwn, GWL_EXSTYLE) Or WindowStylesEx.WS_EX_TOOLWINDOW Or WindowStylesEx.WS_EX_LAYERED)
                                         SetLayeredWindowAttributes(hwn, 0, 0, LWA_ALPHA)
                                     Next
                                     For Each hwn In centList
                                         Dim rcW As New RECT
                                         GetClientRect(hwn, rcW)
                                         Dim rcSw As New RECT
                                         GetWindowRect(ScalaHandle, rcSw)
                                         Dim rcSc As New RECT
                                         GetClientRect(ScalaHandle, rcSc)
                                         SetWindowPos(hwn, SWP_HWND.TOP, rcSw.left + (rcSc.right - rcW.right) / 2, rcSw.top + (rcSc.bottom - rcW.bottom) / 2, 0, 0, SetWindowPosFlags.IgnoreResize)
                                     Next

                                 Loop While swErrorHoist.ElapsedMilliseconds <= 10000
                             End Sub)
        End If
    End Sub
    Dim swErrorHoist As Stopwatch
    Public Function GetParentPid(pid As Integer) As Integer
        Try
            Using proc As Process = Process.GetProcessById(pid)
                Dim pbi As New PROCESS_BASIC_INFORMATION()
                Dim retLen As Integer = 0
                Dim status As Integer = NtQueryInformationProcess(proc.Handle, 0, pbi, Marshal.SizeOf(pbi), retLen)
                If status = 0 Then
                    Return pbi.InheritedFromUniqueProcessId.ToInt32()
                End If
            End Using
        Catch ex As Exception
            Debug.Print($"NtQueryInformationProcess failed for {pid}: {ex.Message}")
        End Try
        Return -1
    End Function

    Private Sub setMenuCursor(menu As ToolStripDropDownMenu, Curs As Cursor)
        menu.Cursor = Curs
        For Each it As ToolStripMenuItem In menu.Items.OfType(Of ToolStripMenuItem).Where(Function(i) Not i.IsDisposed)
            If it.HasDropDown AndAlso it.DropDown.Visible AndAlso Not it.IsDisposed Then
                setMenuCursor(it.DropDown, Curs)
            End If
        Next
    End Sub

    Private Sub ChangeLinksDir()
        dBug.Print("changeLinksDir")
        Me.TopMost = False
        'Using fb As New FolderBrowserDialog

        Try
            Dim fp As New FolderPicker With {
                .Title = "Select Folder Containing Your Shortcuts - ScalA",
                .Multiselect = False,
                .InputPath = IO.Path.GetFullPath(My.Settings.links)}
            If fp.ShowDialog(Me) = True Then
                If fp.ResultPath = System.IO.Path.GetPathRoot(fp.ResultPath) AndAlso
                        CustomMessageBox.Show(Me, "Warning: Selecting a root path is not recommended" & vbCrLf &
                                        $"Are you sure you want to use {fp.ResultPath}?", "Warning",
                                        MessageBoxButtons.YesNo, MessageBoxIcon.Information) = DialogResult.No Then Throw New Exception("dummy")
                If My.Settings.links <> fp.ResultPath Then
                    My.Settings.links = fp.ResultPath
                    UpdateWatchers(My.Settings.links)
                End If
            End If
        Catch
        Finally
            Me.TopMost = My.Settings.topmost
        End Try
    End Sub


    Private Sub cmsQuit_Opened(sender As ContextMenuStrip, e As EventArgs) Handles cmsQuit.Opened
        Dim hwnd As IntPtr = sender.Handle

        Dim rcC As RECT 'clientrect
        GetClientRect(hwnd, rcC)

        'Dim rcW As RECT
        'GetWindowRect(hwnd, rcW)

        Dim QBloc As Point = pnlButtons.PointToScreen(btnQuit.Location)

        Dim loc As Point = New Point(QBloc.X + btnQuit.Width - rcC.right, QBloc.Y + btnQuit.Height)

        ' move menu to correct loc
        SetWindowPos(hwnd, SWP_HWND.TOPMOST, loc.X, loc.Y, -1, -1, SetWindowPosFlags.IgnoreZOrder Or SetWindowPosFlags.IgnoreResize Or SetWindowPosFlags.DoNotActivate)

        sender.Opacity = 1
    End Sub

    Private Sub ActiveOverviewToolStripMenuItem_Click(sender As ToolStripMenuItem, e As EventArgs) Handles ActiveOverviewToolStripMenuItem.Click
        dBug.Print($"active overview alt {sender.Checked}")
        My.Settings.gameOnOverview = sender.Checked
        AButton.ActiveOverview = sender.Checked

        If Not sender.Checked Then
            AstoniaProcess.RestorePos(True)
            AltPP = Nothing
            Detach(True)
        End If
    End Sub

    Private Sub SidebarModeToolStripMenuItem_MouseEnter(sender As ToolStripMenuItem, e As EventArgs) Handles SidebarModeToolStripMenuItem.MouseEnter, ActiveOverviewToolStripMenuItem.MouseEnter
        Dim rc = New RECT(sender.Owner.RectangleToScreen(sender.Bounds))
        Debug.Print($"sidebarmh {rc}")
        CustomToolTip.ShowTooltipWithDelay(sender.ToolTipText, cmsAlt.Handle, rc, (sender.ToolTipText.Count(Function(c) c = vbLf) + 5) * 1000)
    End Sub
End Class

Public Structure QLInfo
    Public path As String
    Public hidden As Boolean
    Public name As String
    Public target As String
    'Public invalidTarget As Boolean
    Public pointsToDir As Boolean
#If DEBUG Then
    Public test As String
#End If
End Structure
Public Structure MenuTag
    Public path As String
    Public action As String
    Public tooltip As String
End Structure

Module ImageExtension
    ''' <summary>
    ''' Returns an image with desired opacity.
    ''' </summary>
    ''' <param name="img">source image</param>
    ''' <param name="opacity">desired opacity</param>
    ''' <returns>Nothing if an exception occurs or opacity is less than 0</returns>
    <Runtime.CompilerServices.Extension()>
    Public Function AsTransparent(ByVal img As Image, ByVal opacity As Single) As Image
        If opacity >= 1.0F Then Return img
        If opacity <= 0.0F Then Return Nothing
        Try
            Dim bmp = New Bitmap(img.Width, img.Height)
            Using gfx = Graphics.FromImage(bmp), attr As New Imaging.ImageAttributes()
                attr.SetColorMatrix(New Imaging.ColorMatrix With {.Matrix33 = opacity})
                gfx.DrawImage(img, New Rectangle(0, 0, bmp.Width, bmp.Height),
                              0, 0, img.Width, img.Height, GraphicsUnit.Pixel, attr)
            End Using
            Return bmp
        Catch ex As Exception
            dBug.Print($"Exception in AsTransparent {ex.Message}")
            Return Nothing
        End Try
    End Function

    Private IconLock As New Object
    <Runtime.CompilerServices.Extension>
    Function addOverlay(bm As Image, over As Bitmap, Optional clone As Boolean = True) As Image
        If bm Is Nothing Then Return Nothing
        If over Is Nothing Then Return bm

        'Dim lockObj = iconLocks.GetOrAdd(bmp, Function(__) New Object())
        'SyncLock lockObj
        Dim bmp As Bitmap = Nothing
        Try
            bmp = If(clone, bm.Clone, bm)
            Using g As Graphics = Graphics.FromImage(bmp)
                g.DrawImage(over, New Rectangle(New Point, bmp.Size))
            End Using
        Catch ex As Exception
            SyncLock IconLock
                Try
                    bmp = If(clone, bm.Clone, bm)
                    Using g As Graphics = Graphics.FromImage(bmp)
                        g.DrawImage(over, New Rectangle(New Point, bmp.Size))
                    End Using
                Catch
                End Try
            End SyncLock
        End Try
        Return bmp
    End Function
End Module
Module EnumerationHelpers

    ''' <summary>
    ''' Wraps an IEnumerable in a throttled producer-consumer queue.
    ''' </summary>
    <Runtime.CompilerServices.Extension>
    Public Function AsThrottled(Of T)(source As IEnumerable(Of T), bufferSize As Integer) As IEnumerable(Of T)

        Dim bc As New BlockingCollection(Of T)(bufferSize)

        Task.Run(Sub()
                     Try
                         For Each item In source
                             bc.Add(item)
                         Next
                     Finally
                         bc.CompleteAdding()
                     End Try
                 End Sub)

        Return bc.GetConsumingEnumerable()
    End Function
End Module