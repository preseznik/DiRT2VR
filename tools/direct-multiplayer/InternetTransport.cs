using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace DiRT2VR.Multiplayer;

// Each PC runs one ordinary XLLN instance. On that PC the other seven
// instance ports are loopback-only proxies. Only the host forwards between
// authenticated guests. The wire carries a slot number, never a UDP target.
internal sealed class InternetTransport : IDisposable
{
    readonly LobbyConnection?[] links=new LobbyConnection?[Grid.Limit];
    readonly UdpClient?[] proxies=new UdpClient?[Grid.Limit];
    readonly int firstPort;
    readonly X509Certificate2? certificate;
    readonly string pin, code;
    readonly CancellationTokenSource stop=new();
    int pending;
    int slot=-1;
    public volatile bool GameRunning;
    internal int GamePort => firstPort+slot;
    internal string Targets => string.Join(",",Enumerable.Range(0,Grid.Limit)
        .Where(i=>i!=slot).Select(i=>$"127.0.0.1:{firstPort+i}"));
    internal string Pin => pin;
    internal string Code => code;

    internal InternetTransport(string? fingerprint=null,string? invite=null,int firstPort=39001)
    {
        this.firstPort=firstPort;
        if (fingerprint==null) {
            using var key=ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var request=new CertificateRequest("CN=DiRT2VR Direct",key,HashAlgorithmName.SHA256);
            using var generated=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5),DateTimeOffset.UtcNow.AddDays(2));
            // Windows Schannel requires a key container for server credentials.
            var pfx=generated.Export(X509ContentType.Pfx);
            try { certificate=X509CertificateLoader.LoadPkcs12(pfx,null,X509KeyStorageFlags.UserKeySet); }
            finally { CryptographicOperations.ZeroMemory(pfx); }
            pin=certificate.GetCertHashString(HashAlgorithmName.SHA256);
            code=Convert.ToHexString(RandomNumberGenerator.GetBytes(6));
            try { Bind(0); }
            catch { Dispose(); throw; }
        } else {
            pin=fingerprint;
            code=invite?.Trim().ToUpperInvariant() ?? "";
            if (code.Length!=12 || !code.All(char.IsAsciiHexDigit)) throw new IOException("Enter the host’s 12-character room code.");
        }
    }

    void Bind(int local)
    {
        if (local<0 || local>=Grid.Limit || slot!=-1) throw new IOException("Invalid Internet driver slot.");
        slot=local;
        for (int i=0;i<Grid.Limit;i++) {
            if (i==slot) continue;
            var udp=proxies[i]=new UdpClient(AddressFamily.InterNetwork);
            udp.ExclusiveAddressUse=true;
            udp.Client.Bind(new IPEndPoint(IPAddress.Loopback,firstPort+i));
            _=ReadGame(udp,i,stop.Token);
        }
    }

    // Only check the pin delivered by the signed directory lookup. The private
    // invitation stays inside TLS, before either player sends a name or grid.
    internal async Task<LobbyConnection> Open(TcpClient socket,CancellationToken cancel)
    {
        if (++pending>12) { --pending; throw new IOException("Too many pending connections."); }
        var ssl=new SslStream(socket.GetStream(),false);
        try {
            socket.NoDelay=true;
            int remote=0;
            if (certificate!=null) {
                await ssl.AuthenticateAsServerAsync(new SslServerAuthenticationOptions {ServerCertificate=certificate},cancel);
                var input=new byte[12];
                await ssl.ReadExactlyAsync(input,cancel);
                if (!CryptographicOperations.FixedTimeEquals(input,Encoding.ASCII.GetBytes(code)))
                    throw new IOException("Room code refused.");
                remote=Array.FindIndex(links,1,l=>l==null);
                if (remote<1) throw new IOException("No free Internet slots.");
            } else {
                await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions {
                    TargetHost="dirt2vr-direct", AllowTlsResume=false,
                    RemoteCertificateValidationCallback=(_,cert,_,_)=>cert?.GetCertHashString(HashAlgorithmName.SHA256)==pin
                },cancel);
                await ssl.WriteAsync(Encoding.ASCII.GetBytes(code),cancel);
                var index=new byte[1];
                await ssl.ReadExactlyAsync(index,cancel);
                if (index[0]==0) throw new IOException("Invalid Internet driver slot.");
                Bind(index[0]);
            }
            cancel.ThrowIfCancellationRequested();
            var link=new LobbyConnection(socket,ssl,this,remote);
            Volatile.Write(ref links[remote],link);
            try {
                if (remote!=0) await ssl.WriteAsync(new byte[]{(byte)remote},cancel);
                return link;
            } catch { link.Dispose(); throw; }
        }
        catch { ssl.Dispose(); throw; }
        finally { --pending; }
    }

    internal void Detach(int remote,LobbyConnection link) =>
        Interlocked.CompareExchange(ref links[remote],null,link);

    async Task ReadGame(UdpClient udp,int destination,CancellationToken cancel)
    {
        while (!cancel.IsCancellationRequested) {
            try {
                var packet=await udp.ReceiveAsync(cancel).ConfigureAwait(false);
                if (!GameRunning || packet.RemoteEndPoint.Port!=GamePort ||
                    !IPAddress.IsLoopback(packet.RemoteEndPoint.Address) || packet.Buffer.Length is 0 or >16384) continue;
                var link=Volatile.Read(ref links[slot==0 ? destination : 0]);
                if (link!=null && (slot!=0 || link.InRace))
                    link.SendGame(slot==0 ? 0 : destination,packet.Buffer);
            }
            catch (SocketException e) when (e.SocketErrorCode==SocketError.ConnectionReset) {} // previous game closed
            catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException or SocketException) { break; }
        }
    }

    internal void Receive(LobbyConnection from,int remote,int route,ReadOnlyMemory<byte> packet)
    {
        if (route<0 || route>=Grid.Limit || Volatile.Read(ref links[remote])!=from) return;
        // Guest frames identify the destination. Host frames identify the source.
        if (slot==0) {
            if (!from.InRace || route==remote) return;
            if (route!=0) {
                var to=Volatile.Read(ref links[route]);
                if (to is {InRace:true}) to.SendGame(remote,packet);
                return;
            }
        }
        int source=slot==0 ? remote : route;
        if (!GameRunning || source==slot) return;
        try { proxies[source]?.Send(packet.Span,new IPEndPoint(IPAddress.Loopback,GamePort)); }
        catch (Exception e) when (e is SocketException or ObjectDisposedException) {}
    }

    public void Dispose()
    {
        GameRunning=false;
        stop.Cancel();
        foreach(var udp in proxies) udp?.Dispose();
        certificate?.Dispose();
    }
}
