using System;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using System.Windows.Forms;
partial class Verse {
    readonly string audioFile=System.IO.Path.ChangeExtension(Application.ExecutablePath,".voice");
    readonly Dictionary<string,Song> recent=new Dictionary<string,Song>();
    readonly Dictionary<string,double> learned=new Dictionary<string,double>();
    readonly List<Tuple<double,string>> rest=new List<Tuple<double,string>>{Tuple.Create(0.0,Note)};
    Onset probe;
    double firstAt,matchShift,modelLength;
    bool scanned,locked,voiceEnabled=false,prepared;
    string plainText="";
    string lookupSource="";
    public string ManualKey {get{return record!="" && (offsets.ContainsKey(record) || anchors.ContainsKey(record))?record:"";}}
    public void RestoreAuto(string token){
        if(token.Length>0 && token==ManualKey)SetDelay(null);
    }
    public bool VoiceEnabled {get{return voiceEnabled;}}
    public void ToggleVoice(){
        voiceEnabled=!voiceEnabled;
        try{System.IO.File.WriteAllText(audioFile,voiceEnabled?"1":"0");}catch{MessageBox.Show("Настройка звука сохранится только до выхода.");}
        if(!voiceEnabled){CancelScan();learned.Clear();matchShift=0;if(approximate && prepared && !Calibrated())ApplyVoice(Math.Min(8,sourceDuration*.045));}
        else scanned=false;
    }
    void LoadVoice(){
        try{voiceEnabled=System.IO.File.ReadAllText(audioFile).Trim()!="0";}catch{}
        Application.ApplicationExit+=(o,e)=>CancelScan();
    }
    void CancelScan(){if(probe!=null)probe.Dispose();probe=null;}
    void ResetVoice(){
        CancelScan();firstAt=matchShift=modelLength=0;scanned=prepared=locked=approximate=false;plainText="";lookupSource="";
    }
    bool Calibrated(){return locked || offsets.ContainsKey(record) || anchors.ContainsKey(record);}
    bool HoldIntro(double time){
        if(probe==null || !probe.QuietIntro || probe.VoiceAt>=0 || time<firstAt || probe.Progress<time-2.6)return false;
        // Never hold a trustworthy timestamp for long merely because the detector missed a quiet voice.
        double gap=sourceDuration-modelLength;
        return time-firstAt < (approximate?38:gap>4?Math.Min(35,gap+1):0);
    }
    void Scan(double pos,double speed,bool jumped){
        if(!voiceEnabled || !view.Enabled || !prepared || Calibrated() || sourceDuration<20 || speed<.8 || speed>1.25){
            CancelScan();return;
        }
        if(jumped){
            CancelScan();scanned=true;
            if(pos<1.5 && !learned.ContainsKey(record))scanned=false;
            if(pos>1.5)return;
        }
        if(probe!=null){
            if(Math.Abs(probe.Now-pos)>1.25){CancelScan();return;}
            if(probe.VoiceAt>=0){
                double detected=probe.VoiceAt;
                bool quiet=probe.QuietIntro;
                CancelScan();
                if(quiet && detected>1.2 && detected<sourceDuration*.72){
                    double shift=detected-firstAt;
                    double mismatch=Math.Abs(sourceDuration-modelLength);
                    bool credible=approximate || Math.Abs(shift)<=Math.Min(65,Math.Max(3,mismatch+2.5));
                    if(credible && (approximate || Math.Abs(shift)>.65)){
                        if(learned.Count>=64)learned.Clear();
                        learned[record]=detected;ApplyVoice(detected);
                    }
                }
            }else if(probe.Finished)CancelScan();
            return;
        }
        if(scanned)return;
        if(learned.ContainsKey(record)){ApplyVoice(learned[record]);scanned=true;return;}
        if(pos<0 || pos>Math.Max(5,Math.Min(20,firstAt-6)))return;
        scanned=true;
        double mismatchSeconds=Math.Abs(sourceDuration-modelLength);
        if(!approximate && mismatchSeconds<1.8 && firstAt<12)return;
        double end=approximate?80:Math.Max(16,firstAt+Math.Min(mismatchSeconds+6,65));
        end=Math.Min(92,Math.Min(end,sourceDuration*.72));
        if(end>pos+3)probe=new Onset(pos,speed,end);
    }
    void ApplyVoice(double detected){
        if(approximate){
            lines=CueSheet.Untimed(plainText,sourceDuration,detected);firstAt=detected;
        }else matchShift=detected-firstAt;
        
    }
    void Install(Song best,string n,string a,double d,string source){
        SelectTiming(n,a,d,best);lookupSource=source;
        modelLength=best.duration>0?best.duration:d;
        locked=source=="Файл" || suggested!=0;
        var cues=CueSheet.Timed(best.syncedLyrics,modelLength);
        approximate=cues.Count==0;
        if(approximate){
            plainText=best.plainLyrics;
            double startAt=source=="Файл"?0:Math.Min(8,d*.045);
            cues=CueSheet.Untimed(plainText,d,startAt);
        }
        if(cues.Count==0){Status("Нет строк");return;}
        firstAt=cues.First(x=>x.Item2!=Note).Item1;
        lines=cues;prepared=true;
        if(voiceEnabled && learned.ContainsKey(record) && !Calibrated()){ApplyVoice(learned[record]);scanned=true;}
    }
    static async Task<Song> Extra(string n,string a,double duration){
        if(String.IsNullOrWhiteSpace(a)||n.Length<2||n.Length>120||a.Length>90||duration<45||duration>900)return null;
        if(Regex.IsMatch(n+" "+a,@"(?i)https?://|\b(cover|mix|remix|караоке|кавер|live|nightcore)\b"))return null;
        using(var client=new WebClient()){
            client.Encoding=Encoding.UTF8;client.Headers["User-Agent"]="VerseDesktop/1.3";
            var task=client.DownloadStringTaskAsync("https://api.lyrics.ovh/v1/"+Uri.EscapeDataString(a)+"/"+Uri.EscapeDataString(n));
            if(await Task.WhenAny(task,Task.Delay(6000))!=task){client.CancelAsync();return null;}
            string response=await task;
            if(response.Length>250000)return null;
            var result=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(response);
            string text;if(!result.TryGetValue("lyrics",out text) || String.IsNullOrWhiteSpace(text)||text.Count(c=>c=='\n')<3)return null;
            return new Song{trackName=n,artistName=a,duration=duration,plainLyrics=text};
        }
    }
    int errors;
    void Retry(bool network){
        errors=Math.Min(errors+1,4);
        retry=DateTime.UtcNow.AddSeconds(network?Math.Min(90,5*(1<<errors)):180);
        Status(network?"Ошибка сети · повторю поиск":"Текст не найден");
    }
    void Nudge(int amount){
        if(record=="")return;
        double[] p;
        if(anchors.TryGetValue(record,out p) && p!=null && p.Length==4){
            double[] adjusted={p[0]+amount,p[1]+amount,p[2]+amount,p[3]+amount};
            SetDelay(delay+amount);anchors[record]=adjusted;SavePoints();
        }else SetDelay((int)Math.Round(delay+matchShift)+amount);
    }
    double CurrentPosition(){
        double t=position+Math.Max(0,watch.Elapsed.TotalSeconds-sampled)*rate;
        return sourceDuration>0?Math.Min(t,sourceDuration):t;
    }
    long sampleStamp;
    double samplePosition,sampleRate;
    void Position(double time,double age,long stamp,double speed,bool changed){
        double predicted=CurrentPosition();
        bool update=changed || stamp!=sampleStamp || Math.Abs(time-samplePosition)>.001 || speed!=sampleRate || rate==0;
        if(update){
            double raw=time+age*speed;
            if(sourceDuration>0 && raw>sourceDuration+1)raw=time;
            position=Math.Max(0,raw);sampled=watch.Elapsed.TotalSeconds;rate=speed;
            sampleStamp=stamp;samplePosition=time;sampleRate=speed;
        }
        bool jumped=!changed && Math.Abs(predicted-CurrentPosition())>.9;
        Scan(CurrentPosition(),speed,jumped);
    }
    void Freeze(){
        if(rate!=0){position=CurrentPosition();rate=0;}
        CancelScan();frames.Stop();Missing();
    }
}
