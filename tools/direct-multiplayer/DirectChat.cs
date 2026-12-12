using System.IO.MemoryMappedFiles;
using System.Text;
using System.Xml.Linq;

namespace DiRT2VR.Multiplayer;

// One private mapping per local race. Each direction has one writer and one reader.
// Publish the UTF-16 length last and clear it only after reading. See direct_chat.cpp.
internal sealed class DirectChat : IDisposable
{
    const int Slots=8, SlotBytes=512, Header=8;
    internal const int Incoming=Header, Outgoing=Header+Slots*SlotBytes, Size=Header+2*Slots*SlotBytes;
    internal readonly string Name=@"Local\DiRT2VR-Chat-"+Guid.NewGuid().ToString("N");
    readonly MemoryMappedFile file;
    readonly MemoryMappedViewAccessor view;
    int incoming, outgoing;

    internal DirectChat()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        file=MemoryMappedFile.CreateNew(Name,Size);
        try { view=file.CreateViewAccessor(); }
        catch { file.Dispose(); throw; }
        view.Write(0,0x31433244); // D2C1
    }

    // The overlay uses the DX11 renderer. Change only this race's disposable
    // hardware snapshot, keeping desktop resolution and all other settings.
    internal static void PrepareDesktop(string run)
    {
        string path=Path.Combine(run,"Documents","My Games","DiRT2","hardwaresettings","hardware_settings_config.xml");
        if (!File.Exists(path)) return;
        var xml=XDocument.Load(path,LoadOptions.PreserveWhitespace);
        var force=xml.Root?.Element("graphics_card")?.Element("directx")?.Attribute("forcedx9");
        if (force!=null && force.Value!="false")
        {
            force.Value="false";
            xml.Save(path,SaveOptions.DisableFormatting);
        }
    }

    internal void Activate() => view.Write(4,1);

    internal bool Display(string line)
    {
        int offset=Incoming+incoming*SlotBytes;
        if (!LobbyConnection.ValidText(line,234) || view.ReadInt32(offset)!=0) return false;
        Thread.MemoryBarrier();
        var bytes=Encoding.Unicode.GetBytes(line);
        view.WriteArray(offset+4,bytes,0,bytes.Length);
        Thread.MemoryBarrier();
        view.Write(offset,line.Length);
        incoming=(incoming+1)%Slots;
        return true;
    }

    internal void Receive(Action<string> send)
    {
        for (int i=0;i<Slots;i++)
        {
            int offset=Outgoing+outgoing*SlotBytes;
            int length=view.ReadInt32(offset);
            if (length==0) break;
            Thread.MemoryBarrier();
            string text="";
            if (length is >0 and <=200)
            {
                var bytes=new byte[length*2];
                view.ReadArray(offset+4,bytes,0,bytes.Length);
                text=Encoding.Unicode.GetString(bytes).Trim();
            }
            Thread.MemoryBarrier();
            view.Write(offset,0);
            outgoing=(outgoing+1)%Slots;
            if (LobbyConnection.ValidText(text,200)) send(text);
        }
    }

    public void Dispose()
    {
        view.Write(4,0);
        view.Dispose();
        file.Dispose();
    }
}
