using System;
using System.IO;
using System.Threading;
using System.Diagnostics;

// One render-only probe, on a low-priority MTA thread. No audio leaves the process.
sealed class Onset : IDisposable {
    volatile bool cancel;
    public volatile bool Finished;
    public volatile bool Failed;
    public volatile bool QuietIntro;
    public volatile float VoiceAt=-1;
    public volatile float Progress;
    readonly double initial,speed,limit;
    readonly Stopwatch timer=Stopwatch.StartNew();
    static readonly object mutex=new object();
    public Onset(double position,double rate,double until){
        initial=position;speed=rate;limit=until;
        var worker=new Thread(Scan){IsBackground=true,Name="Verse · onset",Priority=ThreadPriority.BelowNormal};
        worker.SetApartmentState(ApartmentState.MTA);worker.Start();
    }
    public void Dispose(){cancel=true;}
    public double Now{get{return initial+timer.Elapsed.TotalSeconds*speed;}}
    internal class Gate {
        int consecutive,quiet;
        double first,peak;
        public bool Intro{get{return quiet>=2;}}
        public double Test(float[] s,double at){
            double vocal=Math.Max(Math.Max(s[24],s[25]),Math.Max(s[31],Math.Max(s[29],s[30])));
            if(s[132]>.42f && s[249]>.06f)vocal=Math.Max(vocal,s[249]*.85);
            if(s[132]>.4f && s[212]>.09f && s[0]>.2f)vocal=Math.Max(vocal,s[0]*.42);
            if(s[494]>.65f || vocal<.055 || (s[132]<.09f && vocal<.35)){
                if(vocal<.02)quiet++;
                consecutive=0;peak=0;return -1;
            }
            if(consecutive++==0)first=at;
            peak=Math.Max(peak,vocal);
            return (consecutive>=2 && peak>.15 || consecutive>=3 && peak>.095) ? first : -1;
        }
    }
    void Scan(){
        try{
            lock(mutex){
                if(cancel)return;
                var gate=new Gate();
                var file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"VerseData","yamnet.onnx");
                using(var model=new Engine(file))
                using(var device=new VerseLoopback()){
                    var samples=new float[15600];int used=0;double last=-1;
                    Action<float[]> consume=chunk=>{
                        double now=Now;
                        if(last>=0 && now-last>.35*speed){used=0;gate=new Gate();}
                        last=now;
                        int i=0;
                        while(!cancel && i<chunk.Length){
                            int count=Math.Min(chunk.Length-i,samples.Length-used);
                            Array.Copy(chunk,i,samples,used,count);used+=count;i+=count;
                            if(used!=samples.Length)continue;
                            double stamp=Math.Max(0,now-(chunk.Length-i+samples.Length-3200)*speed/16000.0);
                            used=0;
                            float max=0;
                            for(int j=0;j<samples.Length;j++)max=Math.Max(max,Math.Abs(samples[j]));
                            float[] scores;
                            if(max<.0002f)scores=new float[521];
                            else{
                                if(max<.2f){float gain=Math.Min(20,.25f/max);for(int j=0;j<samples.Length;j++)samples[j]*=gain;}
                                scores=model.Predict(samples);
                            }
                            double hit=gate.Test(scores,stamp);
                            QuietIntro=gate.Intro;Progress=(float)now;
                            if(hit>=0){VoiceAt=(float)hit;cancel=true;}
                        }
                        Array.Clear(chunk,0,chunk.Length);
                    };
                    while(!cancel && Now<limit && timer.Elapsed.TotalSeconds<95){
                        device.Pump(consume);
                        if(last<0 && timer.Elapsed.TotalSeconds>6)break;
                        if(last>=0 && Now-last>5*speed)break;
                        if(!cancel)Thread.Sleep(65);
                    }
                    Array.Clear(samples,0,samples.Length);
                }
            }
        }catch(Exception){Failed=true;}finally{Finished=true;}
    }
}
