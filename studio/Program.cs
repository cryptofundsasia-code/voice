using System.Net.Http.Json;
using System.Net.Http;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
using System.Reflection;
using System.Diagnostics;
using System.Media;
using System.Text;
using System.Text.Json;
using NAudio.Wave;

class Studio : Form {
    const string Piper="VAIS · Tiếng Việt";
    readonly WebView2 web=new(){Dock=DockStyle.Fill};
    readonly string job="job-"+Guid.NewGuid().ToString("N");
    readonly List<string> voices=new();
    Take? take;
    byte[]? audio;
    WaveInEvent? mic;
    WaveFileWriter? writer;
    SoundPlayer? player;
    bool busy;
    record Request(string op,string text,string voice);
    [STAThread] static int Main(string[] args){
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);
        if(args is ["--test"]){
            var b=File.ReadAllBytes("test.wav");
            var a=Take.Make("  Chào Bến Tre!\r\nĐặng 01","Hải Đăng","stt",b);
            a.Save("test.giong",b);
            var (t,w)=Take.Load("test.giong");
            if(t!=a || !w.SequenceEqual(b))return 1;
            using(var z=System.IO.Compression.ZipFile.Open("test.giong",System.IO.Compression.ZipArchiveMode.Update)){
                using var f=z.GetEntry("goc.wav")!.Open(); f.WriteByte((byte)(b[0]^1));
            }
            try {Take.Load("test.giong");return 2;}catch(InvalidDataException){return 0;}
        }
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Studio()); return 0;
    }
    public Studio(){
        Text="Giọng Việt  •  Long Ngo"; Width=1040;Height=750; MinimumSize=new Size(740,610);
        Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Controls.Add(web);
        Shown+=async (_,_)=>{
            try{
                Directory.CreateDirectory(job);
                if(File.Exists("voices.json")) voices.AddRange(JsonSerializer.Deserialize<string[]>(File.ReadAllText("voices.json"))!);
                if(File.Exists("piper/tokens.txt")) voices.Add(Piper);
                if(voices.Count==0)throw new Exception("Chưa cài mô hình. Hãy chạy install.ps1.");
                string Resource(string name){
                    using var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Voice.ui."+name)!);
                    return r.ReadToEnd();
                }
                var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LongNgo","VoiceWeb"));
                await web.EnsureCoreWebView2Async(env);
                var core=web.CoreWebView2;
                core.Settings.AreDevToolsEnabled=false; core.Settings.AreDefaultContextMenusEnabled=false;
                core.NavigationStarting+=(_,a)=>a.Cancel=a.Uri!="about:blank" && !a.Uri.StartsWith("data:text/html");
                core.NewWindowRequested+=(_,a)=>a.Handled=true;
                core.WebMessageReceived+=async (_,e)=>{
                    if(busy)return;
                    busy=true;
                    try {await ProcessRequest(JsonSerializer.Deserialize<Request>(e.WebMessageAsJson)!);}
                    catch(Exception ex){Send(ex.Message);}
                    finally{busy=false;}
                };
                core.NavigateToString(Resource("index.html").Replace("/*APP*/",Resource("app.js")));
            }catch(Exception e){MessageBox.Show(e.Message);Close();}
        };
        FormClosing+=(_,e)=>{if(busy||mic!=null){e.Cancel=true; MessageBox.Show("Hãy dừng ghi và đợi xử lý xong.");}};
        FormClosed+=(_,_)=>{player?.Dispose();if(Directory.Exists(job))Directory.Delete(job,true);};
    }
    void Send(string message,bool load=false)=>web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new{
        message,voices,recording=mic!=null,hasAudio=audio!=null,take=load?take:null
    }));
    async Task Run(string exe,params string[] args){
        var p=new ProcessStartInfo(Path.GetFullPath(exe)){UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardError=true,StandardErrorEncoding=Encoding.UTF8};
        p.Environment["PYTHONUTF8"]="1";
        foreach(var a in args)p.ArgumentList.Add(a);
        using var proc=Process.Start(p)!;
        var read=proc.StandardError.ReadToEndAsync();
        using var timer=new CancellationTokenSource(TimeSpan.FromMinutes(15));
        try{await proc.WaitForExitAsync(timer.Token);}catch(OperationCanceledException){proc.Kill(true);throw new Exception("Quá thời gian xử lý.");}
        string err=await read;
        if(proc.ExitCode!=0)throw new Exception("Lỗi bộ máy "+proc.ExitCode+" • "+err[Math.Max(0,err.Length-420)..]);
    }
    async Task ProcessRequest(Request q){
        string wav=job+"/clip.wav",txt=job+"/text.txt";
        if(q.op=="ready"){Send("Sẵn sàng • Xử lý trên máy");return;}
        if(q.op=="stop"){mic?.StopRecording();return;}
        if(mic!=null){Send("Đang thu âm");return;}
        if(q.op=="play" && audio!=null){
            player?.Dispose();player=new SoundPlayer(new MemoryStream(audio));player.Play();Send("Đang phát bản gốc");return;
        }
        player?.Stop();
        if(q.op=="open" || q.op=="stt"){
            using var d=new OpenFileDialog{Filter=q.op=="open"?"Phiên Giọng Việt|*.giong":"WAV đơn kênh PCM 16 bit|*.wav"};
            if(d.ShowDialog()!=DialogResult.OK){Send("Đã hủy");return;}
            if(q.op=="open"){
                (take,audio)=Take.Load(d.FileName);Send("Đã khôi phục phiên • "+take.id[..8],true);return;
            }
            if(new FileInfo(d.FileName).Length>Take.MaxAudio)throw new Exception("Giới hạn WAV 64 MiB.");
            File.Copy(d.FileName,wav,true);
        }
        if(q.op=="save" || q.op=="export"){
            if(audio==null || take==null)throw new Exception("Chưa có bản thu.");
            if(q.op=="save" && (take.text.ReplaceLineEndings("\n")!=q.text || take.voice!=q.voice))throw new Exception("Nội dung đã đổi. Hãy tạo giọng mới trước khi lưu phiên.");
            using var d=new SaveFileDialog{Filter=q.op=="save"?"Phiên Giọng Việt|*.giong":"Âm thanh|*.wav",FileName="GiongViet-"+take.id[..8]};
            if(d.ShowDialog()!=DialogResult.OK){Send("Đã hủy");return;}
            if(q.op=="save")take.Save(d.FileName,audio);else File.WriteAllBytes(d.FileName,audio);
            Send("Đã lưu "+Path.GetFileName(d.FileName));return;
        }
        if(!voices.Contains(q.voice))throw new Exception("Chọn giọng đã cài trên máy.");
        if(q.op=="record"){
            mic=new WaveInEvent{WaveFormat=new WaveFormat(16000,16,1)};
            try{
                writer=new WaveFileWriter(wav,mic.WaveFormat);
                mic.DataAvailable+=(_,a)=>{writer!.Write(a.Buffer,0,a.BytesRecorded);if(writer.Length>=19200000)mic?.StopRecording();};
                mic.RecordingStopped+=async (_,a)=>{
                    busy=true;
                    try{
                        writer?.Dispose();mic?.Dispose();mic=null;
                        if(a.Exception!=null)throw a.Exception;
                        await ProcessRequest(q with {op="captured"});
                    }catch(Exception e){Send(e.Message);}finally{busy=false;}
                };
                mic.StartRecording();Send("Đang ghi • Tối đa 10 phút");return;
            }catch{writer?.Dispose();mic?.Dispose();mic=null;throw;}
        }
        string text=q.text;
        if(q.op=="tts"){
            if(string.IsNullOrWhiteSpace(text)||text.Length>3000)throw new Exception("Nhập từ 1 đến 3.000 ký tự.");
            File.WriteAllText(txt,text.Normalize());
            File.Delete(wav);
            if(q.voice==Piper)await Run("voice-core.exe","tts",txt,wav);
            else if(File.Exists("cit-local.flag")){
                using var client=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromMinutes(10)};
                using var response=await client.PostAsJsonAsync("http://127.0.0.1:8001/api/tts/generate",
                    new {text=text.Normalize(),voice_id=q.voice,format="wav"});
                response.EnsureSuccessStatusCode();
                var bytes=await response.Content.ReadAsByteArrayAsync();
                if(bytes.Length<44 || bytes.Length>Take.MaxAudio || Encoding.ASCII.GetString(bytes,0,4)!="RIFF" || Encoding.ASCII.GetString(bytes,8,4)!="WAVE")
                    throw new InvalidDataException("CIT chưa trả về WAV.");
                File.WriteAllBytes(wav,bytes);
            }
            else await Run("py/Scripts/python.exe","turbo.py","speak",txt,wav,q.voice);
        }else if(q.op is "stt" or "captured"){
            using(var reader=new WaveFileReader(wav)){
                var f=reader.WaveFormat;
                if(f.Encoding!=WaveFormatEncoding.Pcm || f.BitsPerSample!=16 || f.Channels!=1 || f.SampleRate<8000 || f.SampleRate>48000 || reader.TotalTime.TotalMinutes>10)
                    throw new Exception("Cần WAV PCM 16 bit đơn kênh, 8–48 kHz, tối đa 10 phút.");
            }
            await Run("voice-core.exe","stt",wav,txt);
            text=File.ReadAllText(txt).Trim();
            if(text=="")throw new Exception("Không nhận ra lời nói.");
        }else throw new Exception("Thao tác không hợp lệ.");
        if(new FileInfo(wav).Length>Take.MaxAudio)throw new Exception("Hãy chia thành đoạn ngắn hơn.");
        audio=File.ReadAllBytes(wav);take=Take.Make(text,q.voice,q.op=="tts"?"tts":"stt",audio);
        Send("Đã tạo phiên • "+take.id[..8],true);
    }
}
