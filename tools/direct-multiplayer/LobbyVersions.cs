using System.Text.RegularExpressions;

namespace DiRT2VR.Multiplayer;

internal static class LobbyVersions
{
    // A version is display text only. Admission always checks the full build.
    internal static string? Requirement(string local, string? build, string? advertised)
    {
        if (build == local) return null;
        string? version = LegacyVersion(build) ?? ValidVersion(advertised);
        return version == null ? "Incompatible (version unknown)" : $"Requires {version}";
    }

    internal static string? ValidVersion(string? value) =>
        value is { Length: <= 20 } && Regex.IsMatch(value, @"\A(?:0|[1-9][0-9]{0,5})(?:\.(?:0|[1-9][0-9]{0,5})){2}\z") ? value : null;

    // These packages predate versioned advertisements. Fingerprints are from
    // their bundled multiplayer module and both native providers. 0.19.5
    // used a different Internet fingerprint from its LAN hello.
    static string? LegacyVersion(string? build) => build switch
    {
        "EEA734C5510706E6F5A5B6429F8190345928E490BF47628AA5DC03853CF17CD1" => "0.18.55",
        "80B5704F1949BC007B712B8327038B9C64789EFE8EEF09E1F2DC0EE1B5285639" => "0.18.56",
        "658A834A4EA913CBFB50B742D353B22B6564FB2487830AE598CEA0FB7BA8F8AB" => "0.19.1",
        "55C871CB383DD256457A34F09CB535DF1AC8BA4F298DDC8822412C56F5C32444" => "0.19.2",
        "63BC2F9098757173103A9BE868CE4E3ADD59FF6A16555BA5B8DF7AAB4ACB9790" => "0.19.3",
        "D63CDCD76B8C53EDA74402EF5B8AB9CCFDC55D16C210AA0558165E7A43AC325C" => "0.19.4",
        "F000AE1584DA24D7D84C11F6A2F5AE8413FDC24DDBA258AB62AB5C165DF6C58A" or
        "BBB2E1B84CC909C73B00DE25D837C0955A7E922FB92341345E3F1AD27866D7B0" => "0.19.5",
        "F1D33C70644A21B0EF0CA97193D8614D2BAB1620C87F23078F0C9EEE1B332433" => "0.19.6",
        "90CF8BA022F770DB5D3BD2A90C79B1F048052AB56F333614E0826190C096818B" => "0.19.7",
        "5687EF0991466417E62877D295E86C6BEF414DB6DE2D2E36923B85FB4BB72279" => "0.19.8",
        "7EBE2E033F83C046FE93BB5B706E0BCF7EFC6BB2833BE6195EF61886AD0F38F1" => "0.19.9",
        "2D770EB30E8278D3FBEDD6A5B44F9E887062F01CDE837524D1422DC2B4BEE409" => "0.19.10",
        _ => null
    };
}
