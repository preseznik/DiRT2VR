using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DiRT2VR.Multiplayer;

// The status as before, and the service's short answer for callers that explain it.
internal sealed class DirectoryException(HttpStatusCode status, string answer) :
    HttpRequestException($"The service answered {(int)status}.",null,status)
{
    public string Answer => answer;
}

// One shared session per launcher process. Serialize sends so valid signatures
// cannot arrive out of order when a refresh overlaps a host heartbeat.
internal sealed class DirectorySession(HttpClient http, ECDsa? testKey = null, string? keyName = null)
{
    private sealed record Grant(string Token, int Seconds);
    private readonly SemaphoreSlim sending = new(1,1);
    private ECDsa? key = testKey;
    private string token = "";
    private long renewAt, sequence;

    // Windows keeps the private key in the current user's software key store.
    // Moving the launcher to a different directory transparently creates a new identity.
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static ECDsa InstallationKey(string? name)
    {
        var folder = Encoding.UTF8.GetBytes(AppContext.BaseDirectory.ToUpperInvariant());
        name ??= "DiRT2VR.directory." + Convert.ToHexString(SHA256.HashData(folder));
        var provider = CngProvider.MicrosoftSoftwareKeyStorageProvider;
        if (!CngKey.Exists(name,provider))
        {
            try
            {
                using var created = CngKey.Create(CngAlgorithm.ECDsaP256,name,new CngKeyCreationParameters {
                    Provider = provider, ExportPolicy = CngExportPolicies.None, KeyUsage = CngKeyUsages.Signing
                });
            }
            catch (CryptographicException) when (CngKey.Exists(name,provider)) { } // Another instance created it.
        }
        using var stored = CngKey.Open(name,provider,CngKeyOpenOptions.Silent);
        return new ECDsaCng(stored);
    }

    internal static bool KeyExists(string name) =>
        OperatingSystem.IsWindows() && CngKey.Exists(name,CngProvider.MicrosoftSoftwareKeyStorageProvider);

    // Deletes a named key and the session that used it. The next request makes a new identity.
    internal async Task Forget()
    {
        await sending.WaitAsync();
        try
        {
            token = "";
            key?.Dispose();
            key = null;
            if (keyName == null || !OperatingSystem.IsWindows() || !KeyExists(keyName)) return;
            using var stored = CngKey.Open(keyName,CngProvider.MicrosoftSoftwareKeyStorageProvider,CngKeyOpenOptions.Silent);
            stored.Delete();
        }
        catch (CryptographicException e) { throw new IOException("Windows could not delete the key.",e); }
        finally { sending.Release(); }
    }

    private async Task<HttpResponseMessage> Signed(HttpMethod method, string path, string body, string owner, CancellationToken cancel)
    {
        key ??= OperatingSystem.IsWindows() ? InstallationKey(keyName) : throw new PlatformNotSupportedException();
        var pub = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
        var seq = sequence.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var data = string.Join('\n',"dirt2vr/1",method.Method,path,pub,token,seq,owner,body);
        var signature = key.SignData(Encoding.UTF8.GetBytes(data),HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        using var message = new HttpRequestMessage(method,path);
        message.Headers.UserAgent.ParseAdd("DiRT2VR/Direct");
        message.Headers.Add("X-D2-Key",pub);
        message.Headers.Add("X-D2-Sequence",seq);
        message.Headers.Add("X-D2-Signature",Convert.ToBase64String(signature));
        if (token.Length != 0) message.Headers.Authorization = new AuthenticationHeaderValue("Bearer",token);
        if (owner.Length != 0) message.Headers.Add("X-Room-Key",owner);
        if (body.Length != 0) message.Content = new StringContent(body,Encoding.UTF8,"application/json");
        return await http.SendAsync(message,cancel);
    }

    internal async Task<byte[]> Send(HttpMethod method, string path, CancellationToken cancel, string body = "", string owner = "")
    {
        await sending.WaitAsync(cancel);
        try
        {
            for (int attempt = 0; ; attempt++)
            {
                if (token.Length == 0 || Environment.TickCount64 >= renewAt)
                {
                    token = "";
                    sequence = 0;
                    using var response = await Signed(HttpMethod.Post,"/v1/session","","",cancel);
                    response.EnsureSuccessStatusCode();
                    var grant = JsonSerializer.Deserialize<Grant>(await response.Content.ReadAsByteArrayAsync(cancel));
                    if (grant is not { Token.Length:64, Seconds: >= 60 and <= 3600 } || !grant.Token.All(char.IsAsciiHexDigit))
                        throw new HttpRequestException("Invalid directory session.");
                    token = grant.Token;
                    renewAt = Environment.TickCount64 + (grant.Seconds - 30) * 1000L;
                }
                sequence++;
                using var result = await Signed(method,path,body,owner,cancel);
                if (result.StatusCode == HttpStatusCode.Unauthorized && attempt == 0)
                {
                    token = "";
                    continue;
                }
                if (!result.IsSuccessStatusCode)
                    throw new DirectoryException(result.StatusCode,await result.Content.ReadAsStringAsync(cancel));
                return await result.Content.ReadAsByteArrayAsync(cancel);
            }
        }
        catch (CryptographicException e) { throw new HttpRequestException("Windows could not sign the directory request.",e); }
        catch (JsonException e) { throw new HttpRequestException("Invalid directory session.",e); }
        finally { sending.Release(); }
    }
}
