' What a host confirms before a lobby is listed on the Internet, in Modern and Classic.
Friend Module InternetHosting
    Public Function Question(name As String, password As String) As String
        Dim access = If(password.Length = 0,
            "This lobby has no password, so anyone can join, strangers too. DiRT 2's network code is old, and a malicious player could try to attack the PCs in the lobby through it." &
            Environment.NewLine & Environment.NewLine & "To play only with people you trust, choose No and set a password.",
            "Players need your password or private room code. Share them only with people you trust.")
        Return $"List your name '{name.Trim()}', track and driver count on the Internet? Joining players can see your public IP." &
            Environment.NewLine & Environment.NewLine & access
    End Function
End Module
