Imports System.IO
Imports System.Net
Imports System.Net.Http
Imports System.Threading
Imports DiRT2VR.Multiplayer

' The Direct lobby's warm-up arena, from the GitHub release of this DiRT2VR version. Checked like an update.
Friend Module ArenaDownload
    Private ReadOnly client As New Lazy(Of HttpClient)(AddressOf UpdateService.CreateClient)
    Public Function Fetcher(context As InstallContext, Optional http As HttpClient = Nothing) As Func(Of ArenaFile, IProgress(Of Integer), CancellationToken, Task(Of String))
        Return Function(file, progress, token) FetchAsync(If(http, client.Value), context, file, progress, token)
    End Function
    Private Async Function FetchAsync(http As HttpClient, context As InstallContext, file As ArenaFile, progress As IProgress(Of Integer), token As CancellationToken) As Task(Of String)
        Dim release As New ReleaseUpdate With {.Download = $"{UpdateService.Releases}/download/v{BuildInfo.Version}/{file.File}",
            .AssetName = file.File, .Size = file.Size, .Digest = file.Sha256}
        Try
            Return Await New UpdateService(http).DownloadAsync(release, ArenaFile.Home(context.UserRoot), progress, token)
        Catch ex As HttpRequestException When ex.StatusCode.HasValue AndAlso ex.StatusCode.Value = HttpStatusCode.NotFound
            Throw New IOException($"GitHub has no arena for DiRT2VR {BuildInfo.Version}. Check for an update.", ex)
        End Try
    End Function
End Module
