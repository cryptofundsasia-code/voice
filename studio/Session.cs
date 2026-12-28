using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

record Take(string id,string text,string voice,string source,string audioSha,string lang="vi-VN",int version=1)
{
    public const int MaxAudio=64*1024*1024;
    public static string Hash(byte[] data)=>Convert.ToHexString(SHA256.HashData(data));
    public static Take Make(string text,string voice,string source,byte[] wav)=>
        new(Guid.NewGuid().ToString("N"),text,voice,source,Hash(wav));
    public void Save(string path,byte[] wav){
        if(Hash(wav)!=audioSha || wav.Length>MaxAudio) throw new InvalidDataException("Âm thanh đã thay đổi.");
        string tmp=path+"."+Guid.NewGuid().ToString("N");
        try {
            using(var z=ZipFile.Open(tmp,ZipArchiveMode.Create)){
                void Write(string name,byte[] data){
                    using var dest=z.CreateEntry(name,CompressionLevel.Fastest).Open();
                    dest.Write(data);
                }
                var meta=JsonSerializer.SerializeToUtf8Bytes(this);
                if(meta.Length>1024*1024)throw new InvalidDataException("Văn bản quá dài.");
                Write("phien.json",meta);
                Write("goc.wav",wav);
                Write("phien.sha256",SHA256.HashData(meta));
            }
            File.Move(tmp,path,true);
        } finally {File.Delete(tmp);}
    }
    public static (Take,byte[]) Load(string path){
        using var z=ZipFile.OpenRead(path);
        byte[] Read(string name,int limit){
            var e=z.GetEntry(name)??throw new InvalidDataException(name);
            if(e.Length>limit)throw new InvalidDataException(name);
            using var f=e.Open();
            var b=new byte[(int)e.Length]; f.ReadExactly(b);
            if(f.ReadByte()!=-1)throw new InvalidDataException(name);
            return b;
        }
        var meta=Read("phien.json",1024*1024);
        if(z.Entries.Count!=3 || !SHA256.HashData(meta).SequenceEqual(Read("phien.sha256",32)))
            throw new InvalidDataException("Sai mã kiểm tra phiên.");
        var t=JsonSerializer.Deserialize<Take>(meta);
        var wav=Read("goc.wav",MaxAudio);
        if(t is not {version:1,lang:"vi-VN"} || Hash(wav)!=t.audioSha || string.IsNullOrWhiteSpace(t.voice) || t.text is null || !Guid.TryParseExact(t.id,"N",out _))
            throw new InvalidDataException("Dữ liệu phiên không khớp.");
        return(t,wav);
    }
}
