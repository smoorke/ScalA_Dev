Imports System.Threading

Module StartupSequence

    Public StartupMutex As Mutex
    Public ReadOnly StartupMutexName As String = $"ScalA_Startup_Mutex_{IPC.MeHash}"

    Sub Main()

        If Environment.OSVersion.Version.Major < 6 AndAlso Environment.OSVersion.Version.Minor < 1 Then
            MessageBox.Show("ScalA requires Windows 7 Or later", "Error", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            Return
        End If

        Dim compEnabled As Boolean = False
        DwmIsCompositionEnabled(compEnabled)
        If Not compEnabled Then
#If DEBUG Then
            If DialogResult.OK = MessageBox.Show("ScalA requires DWM Composition to be on (Aero Theme)", "Error", MessageBoxButtons.OKCancel, MessageBoxIcon.Exclamation) Then
                Return
            End If
#Else
            MessageBox.Show("ScalA requires DWM Composition to be on (Aero Theme)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            Return
#End If
        End If

        Dim createdNew As Boolean
        If My.Settings.SingleInstance Then
            StartupMutex = New Mutex(True, StartupMutexName, createdNew)
            If Not Environment.GetCommandLineArgs().Contains("--restart") Then
                If Not createdNew Then
                    Debug.Print("Second instance detected.")

                    Dim primaryHwnd As IntPtr = IntPtr.Zero
                    For attempt As Integer = 1 To 20
                        primaryHwnd = IPC.GetPrimaryWindowInfo().Item1
                        If primaryHwnd <> IntPtr.Zero Then Exit For
                        Thread.Sleep(100)
                    Next

                    If primaryHwnd <> IntPtr.Zero Then
                        If IsIconic(primaryHwnd) Then
                            SendMessage(primaryHwnd, WM_SYSCOMMAND, SC_RESTORE, IntPtr.Zero)
                        End If

                        Dim si As ScalAInfo = IPC.GetOtherInstancesWithSamePath().FirstOrDefault()
                        If si.isOnOverview Then
                            SetForegroundWindow(primaryHwnd)
                        Else
                            Try
                                Dim pp As Process = Process.GetProcessById(si.AltPPid)
                                If pp.MainWindowHandle <> IntPtr.Zero Then
                                    If IsIconic(pp.MainWindowHandle) Then
                                        SendMessage(pp.MainWindowHandle, WM_SYSCOMMAND, SC_RESTORE, IntPtr.Zero)
                                    End If
                                    AppActivate(si.AltPPid)
                                Else
                                    SetForegroundWindow(primaryHwnd)
                                End If
                            Catch ex As Exception
                                SetForegroundWindow(primaryHwnd)
                            End Try
                        End If
                    End If

                    ' Always exit when another instance already owns the mutex
                    Return
                End If
            End If
        End If

        Try
            Application.EnableVisualStyles()
            Application.SetCompatibleTextRenderingDefault(False)
            Application.Run(FrmMain)
            My.Settings.Save()
        Finally
            If StartupMutex IsNot Nothing Then
                Try
                    StartupMutex.ReleaseMutex()
                Catch ex As ApplicationException
                    ' Mutex was not owned by this thread
                End Try
                StartupMutex.Dispose()
            End If
        End Try
    End Sub
End Module
