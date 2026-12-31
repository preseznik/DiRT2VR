using System.IO.MemoryMappedFiles;
using System.Text;

namespace DiRT2VR.Multiplayer;

// What a game shows of the warm-up arena's drivers. "Spawns" is how many new cars this player has been given so far.
internal sealed record ArenaView(ArenaViewRow[] Rows,int Own,int Spawns,int NoteNumber,string Note);
internal sealed record ArenaViewRow(string Name,int Health,int Points,bool Wrecked,bool Safe);

// The launcher's end of the list in the arena's game: a private mapping for each game. The table is written whole, with an odd
// version meanwhile; the game fills the hits and the launcher empties them. See src/arena_board.cpp and live-entry/respawn.inc.
internal sealed class ArenaBoard : IDisposable
{
    const int Version=4, Asked=8, Done=12, Table=16, Rows=Table+16, RowBytes=64, NameLength=24, Note=Rows+8*RowBytes, NoteLength=64,
        Hits=Note+2*NoteLength, HitBytes=32, Size=Hits+8*HitBytes;
    internal readonly string Name=@"Local\DiRT2VR-Arena-"+Guid.NewGuid().ToString("N");
    readonly MemoryMappedFile file;
    readonly MemoryMappedViewAccessor view;
    ArenaView? shown;
    int version, next;

    internal ArenaBoard()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        file=MemoryMappedFile.CreateNew(Name,Size);
        try { view=file.CreateViewAccessor(); }
        catch { file.Dispose(); throw; }
        view.Write(0,0x31413244); // D2A1
    }

    // False when the game could not give the driver a new car.
    internal bool CanRespawn => view.ReadInt32(Done)>=0;
    internal int Respawned => view.ReadInt32(Done);

    internal void Show(ArenaView? board)
    {
        if (board==null || board==shown) return;
        shown=board;
        view.Write(Version,++version);
        Thread.MemoryBarrier();
        int count=Math.Min(board.Rows.Length,Grid.Limit);
        view.Write(Table,count);
        view.Write(Table+4,board.Own);
        view.Write(Table+8,board.NoteNumber);
        view.Write(Table+12,Text(Note,board.Note,NoteLength));
        for (int i=0;i<count;i++)
        {
            int at=Rows+i*RowBytes;
            var row=board.Rows[i];
            view.Write(at,row.Health);
            view.Write(at+4,row.Points);
            view.Write(at+8,(row.Wrecked ? 1 : 0)|(row.Safe ? 2 : 0));
            view.Write(at+12,Text(at+16,row.Name,NameLength));
        }
        Thread.MemoryBarrier();
        view.Write(Version,++version);
        if (board.Spawns>view.ReadInt32(Asked)) view.Write(Asked,board.Spawns);
    }

    int Text(int at,string text,int most)
    {
        if (text.Length>most) text=text[..(most-1)]+"…";
        var bytes=Encoding.Unicode.GetBytes(text);
        view.WriteArray(at,bytes,0,bytes.Length);
        return text.Length;
    }

    internal void Receive(Action<ArenaHit> report)
    {
        for (int i=0;i<8;i++)
        {
            int at=Hits+next*HitBytes;
            if (view.ReadInt32(at)==0) return;
            Thread.MemoryBarrier();
            var hit=new ArenaHit(view.ReadInt32(at+4),view.ReadInt32(at+8),view.ReadInt32(at+12),view.ReadInt32(at+16),view.ReadInt32(at+20));
            Thread.MemoryBarrier();
            view.Write(at,0);
            next=(next+1)%8;
            report(hit);
        }
    }

    public void Dispose() { view.Dispose(); file.Dispose(); }
}
