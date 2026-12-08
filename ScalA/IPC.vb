Imports System.IO.MemoryMappedFiles
Imports System.Runtime.InteropServices
Imports System.Threading
Imports System.Security.Cryptography
Imports System.Text
Module IPC

    Public ReadOnly MeHash As String = GetPathKey(Application.ExecutablePath) 'Application.ExecutablePath.Replace(":", "").Replace("\", "").Replace(".", "")
    Private ReadOnly _mmfSI As MemoryMappedFile = MemoryMappedFile.CreateOrOpen($"ScalA_IPCSI_{MeHash}", 1 + 1)
    Private ReadOnly _mmvaSI As MemoryMappedViewAccessor = _mmfSI.CreateViewAccessor()

    Private Function GetPathKey(exePath As String) As String
        Dim normalized As String = IO.Path.GetFullPath(exePath).ToLowerInvariant()
        Using sha As SHA256 = SHA256.Create()
            Dim hashBytes As Byte() = sha.ComputeHash(Encoding.UTF8.GetBytes(normalized))
            Return BitConverter.ToString(hashBytes).Replace("-", "")
        End Using
    End Function

    Public Property AlreadyOpen As Boolean
        Get
            Return _mmvaSI.ReadBoolean(0)
        End Get
        Set(value As Boolean)
            _mmvaSI.Write(0, value)
        End Set
    End Property
    Public Property RequestActivation As Boolean
        Get
            Return _mmvaSI.ReadBoolean(1)
        End Get
        Set(ByVal value As Boolean)
            _mmvaSI.Write(1, value)
        End Set
    End Property

    ' Dedicated MMF for sharing the primary instance's HWND and PID
    Private ReadOnly _mmfPrimary As MemoryMappedFile = MemoryMappedFile.CreateOrOpen($"ScalA_PrimaryInstanceInfo{MeHash}", Marshal.SizeOf(Of IntPtr) + Marshal.SizeOf(Of Integer))
    Private ReadOnly _mmvaPrimary As MemoryMappedViewAccessor = _mmfPrimary.CreateViewAccessor()

    ' Called by the First Instance once FrmMain is loaded and has a valid Handle
    Public Sub RegisterPrimaryWindow(hwnd As IntPtr, pid As Integer)
        _mmvaPrimary.Write(0, hwnd)
        _mmvaPrimary.Write(IntPtr.Size, pid)
    End Sub

    ' Called by the Second Instance to read the First Instance's HWND
    Public Function GetPrimaryWindowInfo() As Tuple(Of IntPtr, Integer)
        Dim hwnd As IntPtr
        Dim pid As Integer
        _mmvaPrimary.Read(0, hwnd)
        _mmvaPrimary.Read(IntPtr.Size, pid)
        Return Tuple.Create(hwnd, pid)
    End Function

    Dim _mmfIPCov As MemoryMappedFile = MemoryMappedFile.CreateOrOpen($"ScalA_IPC_{scalaPID}", Marshal.SizeOf(Of Integer) * 4)
    Dim _mmvaIPCov As MemoryMappedViewAccessor = _mmfIPCov.CreateViewAccessor()

    Enum MMIPC
        WhiteList = 0
        SelectAlt = 4
        ScalaHandle = 8
        ScalaPId = 12
    End Enum


    Public Sub AddToWhitelistOrRemoveFromBL(spId As Integer, apId As Integer)
        If spId = scalaPID Then
            _mmvaIPCov.Write(MMIPC.WhiteList, apId)
        Else
            Using _mmfIPC As MemoryMappedFile = MemoryMappedFile.CreateOrOpen($"ScalA_IPC_{spId}", Marshal.SizeOf(Of Integer) * 4),
                  _mmvaIPC As MemoryMappedViewAccessor = _mmfIPC.CreateViewAccessor()
                _mmvaIPC.Write(0, apId)
            End Using
        End If
    End Sub

    Public Function AddToWhitelistOrRemoveFromBL(Optional spId As Integer = 0) As Integer
        If spId = 0 Then spId = scalaPID
        If spId = scalaPID Then
            Return _mmvaIPCov.ReadInt32(MMIPC.WhiteList)
        Else
            Using _mmfIPC As MemoryMappedFile = MemoryMappedFile.CreateOrOpen($"ScalA_IPC_{spId}", Marshal.SizeOf(Of Integer) * 4),
                  _mmvaIPC As MemoryMappedViewAccessor = _mmfIPC.CreateViewAccessor()
                Return _mmvaIPC.ReadInt32(MMIPC.WhiteList)
            End Using
        End If
    End Function

    Public Sub SelectAlt(spID As Integer, apID As Integer)
        If spID = scalaPID Then
            _mmvaIPCov.Write(MMIPC.SelectAlt, apID)
            _mmvaIPCov.Write(MMIPC.ScalaHandle, ScalaHandle)
            _mmvaIPCov.Write(MMIPC.ScalaPId, scalaPID)
            SelectSema.Release()
        Else
            Using _mmfIPC As MemoryMappedFile = MemoryMappedFile.CreateOrOpen($"ScalA_IPC_{spID}", Marshal.SizeOf(Of Integer) * 4),
                  _mmvaIPC As MemoryMappedViewAccessor = _mmfIPC.CreateViewAccessor()
                _mmvaIPC.Write(MMIPC.SelectAlt, apID)
                _mmvaIPC.Write(MMIPC.ScalaHandle, ScalaHandle)
                _mmvaIPC.Write(MMIPC.ScalaPId, scalaPID)
                Using sem As Semaphore = New Semaphore(0, 1, $"ScalA_IPC_Sema_{spID}")
                    sem.Release()
                End Using
            End Using
        End If
        Try
            If apID <> 0 AndAlso SelectDoneSema.WaitOne(1000) Then
                AppActivate(apID)
            End If
        Catch ex As Exception

        Finally
            If apID <> 0 Then FrmMain.BringToFront()
        End Try
    End Sub
    ''' <summary>
    ''' Read Alt to Select 
    ''' </summary>
    ''' <param name="spId"></param>
    ''' <returns>AltID to select,sending ScalA handle and sending scala pID</returns>
    Public Function ReadSelectAlt(Optional spId As Integer = 0) As Tuple(Of Integer, Integer, Integer)
        If spId = 0 Then spId = scalaPID
        If spId = scalaPID Then

            Return Tuple.Create(_mmvaIPCov.ReadInt32(MMIPC.SelectAlt), _mmvaIPCov.ReadInt32(MMIPC.ScalaHandle), _mmvaIPCov.ReadInt32(MMIPC.ScalaPId))
        Else
            Using _mmfIPC As MemoryMappedFile = MemoryMappedFile.CreateOrOpen($"ScalA_IPC_{spId}", Marshal.SizeOf(Of Integer) * 4),
                  _mmvaIPC As MemoryMappedViewAccessor = _mmfIPC.CreateViewAccessor()
                Return Tuple.Create(_mmvaIPC.ReadInt32(MMIPC.SelectAlt), _mmvaIPC.ReadInt32(MMIPC.ScalaHandle), _mmvaIPC.ReadInt32(MMIPC.ScalaPId))
            End Using
        End If
    End Function

    Private SelectSema As New Semaphore(0, 1, $"ScalA_IPC_Sema_{scalaPID}")
    Private SelectDoneSema As New Semaphore(0, 1, $"ScalA_IPC_SemaDone_{scalaPID}")

    Public SidebarSender As Process = Nothing
    Public SidebarSenderhWnd As IntPtr = IntPtr.Zero

    Public Sub SelectSemaThread(frm As FrmMain)
        While True
            SelectSema.WaitOne()
            Dim selectAlt As Tuple(Of Integer, Integer, Integer) = ReadSelectAlt()
            If selectAlt.Item1 = 0 Then
                SidebarSender = Nothing
                SidebarSenderhWnd = IntPtr.Zero
            Else
                Try
                    SidebarSender = Process.GetProcessById(selectAlt.Item3)
                    SidebarSenderhWnd = selectAlt.Item2
                    With frm
                        .Invoke(Sub()
                                    .PopDropDown(.cboAlt)
                                    .cboAlt.SelectedItem = CType(Process.GetProcessById(selectAlt.Item1), AstoniaProcess)
                                End Sub)
                    End With
                Catch
                Finally
                    Using sem As Semaphore = New Semaphore(0, 1, $"ScalA_IPC_SemaDone_{selectAlt.Item3}")
                        sem.Release()
                    End Using
                End Try
            End If
        End While
    End Sub


    Private ReadOnly OrigScalAfname As String = scalaProc.MainModule.FileVersionInfo.OriginalFilename

    ''' <summary>
    ''' Is process ScalA?
    ''' </summary>
    ''' <param name="p"></param>
    ''' <returns></returns>
    <System.Runtime.CompilerServices.Extension()>
    Public Function IsScalA(p As Process) As Boolean
        Try
            Return p.MainModule.FileVersionInfo.OriginalFilename = OrigScalAfname
        Catch ex As System.ComponentModel.Win32Exception
            Dim processPath As String = ""

            Dim processHandle As IntPtr = OpenProcess(ProcessAccessFlags.QueryLimitedInformation, False, p.Id)
            Try
                If Not processHandle = IntPtr.Zero Then
                    Dim buffer As New System.Text.StringBuilder(1024)
                    If QueryFullProcessImageName(processHandle, 0, buffer, buffer.Capacity) Then
                        processPath = buffer.ToString()
                    End If
                End If
            Finally
                CloseHandle(processHandle)
            End Try

            If String.IsNullOrEmpty(processPath) Then Return False

            Return FileVersionInfo.GetVersionInfo(processPath).OriginalFilename = OrigScalAfname

        Catch ex As Exception
            Return False
        End Try
    End Function
    ''' <summary>
    ''' Gets the actual ScalA MainWindoHandle.
    ''' Process.MainWindowHandle is null for attached ScalA
    ''' </summary>
    ''' <param name="p"></param>
    ''' <returns></returns>

    <System.Runtime.CompilerServices.Extension()>
    Public Function GetWindowHandle(p As Process) As IntPtr
        _mutex.WaitOne()
        Try
            Dim sharednum = _mmvaInstances.ReadInt32(0)

            Dim _Instances(sharednum - 1) As ScalAInfo
            _mmvaInstances.ReadArray(Of ScalAInfo)(4, _Instances, 0, sharednum)

            If p.IsScalA Then
                Return _Instances.FirstOrDefault(Function(si) si.pid = p.Id).handle
            Else
                Return p.MainWindowHandle
            End If
        Finally
            _mutex.ReleaseMutex()
        End Try
    End Function

    <StructLayout(LayoutKind.Sequential)> '64 bytes
    Public Structure ScalAInfo
        Public pid As Integer
        Public isOnOverview As Boolean
        Public handle As IntPtr
        Public AltPPid As Integer
        Public showingSomeones As Boolean

        Private padding2 As Long
        Private Padding3 As Long
        Private padding4 As Long
        Private padding5 As Long
        Private Padding6 As Long

        Public Shared Operator =(i1 As ScalAInfo, i2 As ScalAInfo) As Boolean
            Return i1.pid = i2.pid
        End Operator

        Public Shared Operator <>(i1 As ScalAInfo, i2 As ScalAInfo) As Boolean
            Return i1.pid <> i2.pid
        End Operator

        Public Sub New(pid As Integer, overview? As Boolean, APid? As Integer, showingSome? As Boolean)
            Me.pid = pid
            If overview IsNot Nothing Then Me.isOnOverview = overview
            Me.handle = ScalaHandle
            If APid IsNot Nothing Then Me.AltPPid = APid
            If showingSome IsNot Nothing Then Me.showingSomeones = showingSome
        End Sub

    End Structure

    Private _mmfInstances As MemoryMappedFile = MemoryMappedFile.CreateOrOpen($"ScalA_IPCInstances", 4 + Marshal.SizeOf(GetType(ScalAInfo)) * (localnum + 1))
    Private _mmvaInstances As MemoryMappedViewAccessor = _mmfInstances.CreateViewAccessor()
    Private localnum As UInteger = 0
    'Private _Instances() As ScalAInfo
    Private _mutex As New Mutex(False, "ScalA_IPCInstances_Mutex")

    Public Sub AddOrUpdateInstance(id As Integer, Optional overview? As Boolean = Nothing, Optional apID? As Integer = Nothing, Optional showsome? As Boolean = Nothing)
        _mutex.WaitOne()
        Try
            Dim sharednum = _mmvaInstances.ReadInt32(0)

            Dim _Instances(sharednum - 1) As ScalAInfo
            _mmvaInstances.ReadArray(Of ScalAInfo)(4, _Instances, 0, sharednum)

            Dim existingIndex As Integer = Array.FindIndex(_Instances, Function(inst) inst.pid = id)

            If existingIndex = -1 Then
                ' The instance does not exist, you can add it now
                ' todo: find an index that has an empty instance
                ReDim Preserve _Instances(sharednum)


                ' Dim showingsome = False // My.Settings.Whitelist todo complete this

                'Dim showsome = Not FrmMain.blackList.Contains("Someone") AndAlso
                '                  (Not FrmMain.topSortList.Contains("Someone") OrElse
                '                   Not FrmMain.botSortList.Contains("Someone"))


                _Instances(sharednum) = New ScalAInfo(id, overview, apID, showsome)

                If sharednum <> localnum Then
                    _mmfInstances = MemoryMappedFile.CreateOrOpen($"ScalA_IPCInstances", 4 + Marshal.SizeOf(GetType(ScalAInfo)) * (sharednum + 1))
                    _mmvaInstances = _mmfInstances.CreateViewAccessor()
                    localnum = sharednum
                End If

                ' Update the shared count 
                _mmvaInstances.Write(0, _Instances.Length)
            Else
                ' The instance already exists, update the existing instance in the array
                _Instances(existingIndex) = New ScalAInfo(id,
                                                          If(overview IsNot Nothing, overview, _Instances(existingIndex).isOnOverview),
                                                          If(apID IsNot Nothing, apID, _Instances(existingIndex).AltPPid),
                                                          If(showsome IsNot Nothing, showsome, _Instances(existingIndex).showingSomeones))
            End If
            ' Write the array back to the memory-mapped file
            _mmvaInstances.Write(0, _Instances.Length)
            _mmvaInstances.WriteArray(4, _Instances, 0, _Instances.Length)
        Finally
            _mutex.ReleaseMutex()
        End Try
    End Sub
    Public Function getInstances() As IEnumerable(Of ScalAInfo)
        _mutex.WaitOne()
        Try
            Dim sharednum = _mmvaInstances.ReadInt32(0)

            If sharednum <> localnum Then
                _mmfInstances = MemoryMappedFile.CreateOrOpen($"ScalA_IPCInstances", 4 + Marshal.SizeOf(GetType(ScalAInfo)) * sharednum)
                _mmvaInstances = _mmfInstances.CreateViewAccessor()
                localnum = sharednum
            End If

            Dim _Instances(sharednum - 1) As ScalAInfo
            _mmvaInstances.ReadArray(4, _Instances, 0, sharednum)

            Dim newInstances = _Instances.Select(Function(si As ScalAInfo)
                                                     Try
                                                         Using pp As Process = Process.GetProcessById(si.pid)
                                                             If Not pp.IsScalA() Then Return New ScalAInfo
                                                             Return si
                                                         End Using
                                                     Catch
                                                         Return New ScalAInfo
                                                     End Try
                                                 End Function).Where(Function(sin) sin.pid <> 0).ToArray

            _Instances = newInstances
            _mmvaInstances.Write(0, _Instances.Length)
            _mmvaInstances.WriteArray(4, _Instances, 0, _Instances.Length)
            Return _Instances
        Finally
            _mutex.ReleaseMutex()
        End Try
    End Function
    Public Function getOtherInstances() As IEnumerable(Of ScalAInfo)
        Return getInstances.Where(Function(si) si.pid <> scalaProc.Id)
    End Function
    Public Function GetOtherInstancesWithSamePath() As IEnumerable(Of ScalAInfo)
        Dim currentPath As String = Application.ExecutablePath

        Return getOtherInstances().Where(Function(si)
                                             Try
                                                 Using p As Process = Process.GetProcessById(si.pid)
                                                     Dim procPath As String = String.Empty

                                                     Try
                                                         procPath = p.MainModule?.FileName
                                                     Catch
                                                         ' Fallback if MainModule throws a Win32Exception due to security/elevation levels
                                                         Dim processHandle As IntPtr = OpenProcess(ProcessAccessFlags.QueryLimitedInformation, False, p.Id)
                                                         If processHandle <> IntPtr.Zero Then
                                                             Dim buffer As New System.Text.StringBuilder(1024)
                                                             If QueryFullProcessImageName(processHandle, 0, buffer, buffer.Capacity) Then
                                                                 procPath = buffer.ToString()
                                                             End If
                                                             CloseHandle(processHandle)
                                                         End If
                                                     End Try

                                                     ' Compare paths case-insensitively (Windows paths are case-insensitive)
                                                     Return Not String.IsNullOrEmpty(procPath) AndAlso
                                                            String.Equals(procPath, currentPath, StringComparison.OrdinalIgnoreCase)
                                                 End Using
                                             Catch
                                                 Return False
                                             End Try
                                         End Function)
    End Function
    Public Function EnumOtherScalAs() As IEnumerable(Of Process)
        Return getOtherInstances.Select(Function(si)
                                            Try
                                                Return Process.GetProcessById(si.pid)
                                            Catch
                                                Return Nothing
                                            End Try
                                        End Function).Where(Function(p) p IsNot Nothing)
    End Function
    Public Function EnumOtherOverviews() As IEnumerable(Of Process)
        Return getOtherInstances.Select(Function(si)
                                            Try
                                                If si.isOnOverview Then
                                                    Return Process.GetProcessById(si.pid)
                                                Else
                                                    Return Nothing
                                                End If
                                            Catch
                                                Return Nothing
                                            End Try
                                        End Function).Where(Function(p) p IsNot Nothing)
    End Function
End Module