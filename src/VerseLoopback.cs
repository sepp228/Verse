using System;
using System.Runtime.InteropServices;

// Poll on one MTA worker. Only the default multimedia render endpoint is opened.
// No files, network, input devices, session mute changes or volume changes.
public sealed class VerseLoopback : IDisposable
{
    const int TargetRate = 16000;
    const uint Loopback = 0x00020000;
    const uint Silent = 2;
    const uint Discontinuity = 1;
    const int Empty = 0x08890001;
    const uint InProcServer = 1;

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class EnumeratorClass {}

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevices {
        [PreserveSig] int EnumAudioEndpoints(int flow, uint mask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice {
        [PreserveSig] int Activate(ref Guid iid, uint context, IntPtr parameters,
            [MarshalAs(UnmanagedType.IUnknown)] out object service);
        [PreserveSig] int OpenPropertyStore(uint access, out IntPtr store);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }
    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IClient {
        [PreserveSig] int Initialize(int mode, uint flags, long bufferTime, long period, IntPtr format, IntPtr session);
        [PreserveSig] int GetBufferSize(out uint frames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint frames);
        [PreserveSig] int IsFormatSupported(int mode, IntPtr format, IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long normal, out long minimum);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr h);
        [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }
    [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPackets {
        [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong frameTime, out ulong qpc);
        [PreserveSig] int ReleaseBuffer(uint frames);
        [PreserveSig] int GetNextPacketSize(out uint frames);
    }

    static void Check(int hr) { if(hr<0) Marshal.ThrowExceptionForHR(hr); }
    static void Release(object com) {
        if(com != null && Marshal.IsComObject(com)) {
            try { Marshal.ReleaseComObject(com); } catch (InvalidComObjectException) {}
        }
    }

    IDevices devices;
    IClient client;
    IPackets packets;
    string endpoint;
    bool started;
    int nextCheck;
    int channels, rate, bytes, skip = -1;
    bool ieee;
    byte[] raw = new byte[0];
    float[] interleaved = new float[0];
    float[] output = new float[2048];
    int used;
    const int Taps = 48, Phases = 128;
    readonly float[] history = new float[64];
    readonly float[] kernel = new float[(Phases+1)*Taps];
    int head, phase;

    public VerseLoopback() {
        try {
            devices=(IDevices)new EnumeratorClass();
            IDevice device;
            Check(devices.GetDefaultAudioEndpoint(0,1,out device)); // eRender, eMultimedia
            try {
                Check(device.GetId(out endpoint));
                Guid iid=typeof(IClient).GUID;
                object service;
                Check(device.Activate(ref iid,InProcServer,IntPtr.Zero,out service));
                client=(IClient)service;
            } finally { Release(device); }
            IntPtr fmt;
            Check(client.GetMixFormat(out fmt));
            try {
                Configure(fmt);
                Check(client.Initialize(0,Loopback,2500000,0,fmt,IntPtr.Zero)); // shared, 250 ms
            } finally { Marshal.FreeCoTaskMem(fmt); }
            Guid packetId=typeof(IPackets).GUID;
            object packetService;
            Check(client.GetService(ref packetId,out packetService));
            packets=(IPackets)packetService;
            Check(client.Start());
            started=true;
            nextCheck=unchecked(Environment.TickCount+3000);
        } catch { Dispose(); throw; }
    }

    void Configure(IntPtr fmt) {
        int tag=(ushort)Marshal.ReadInt16(fmt,0);
        channels=Marshal.ReadInt16(fmt,2);
        rate=Marshal.ReadInt32(fmt,4);
        int align=Marshal.ReadInt16(fmt,12);
        int bits=Marshal.ReadInt16(fmt,14);
        if(tag==0xfffe && Marshal.ReadInt16(fmt,16)>=22) {
            Guid subtype=(Guid)Marshal.PtrToStructure(IntPtr.Add(fmt,24),typeof(Guid));
            if(subtype==new Guid("00000001-0000-0010-8000-00aa00389b71"))tag=1;
            if(subtype==new Guid("00000003-0000-0010-8000-00aa00389b71"))tag=3;
            int mask=Marshal.ReadInt32(fmt,20);
            if(channels>2 && (mask & 8)!=0) {
                skip=0; for(int x=mask & 7;x>0;x>>=1)skip+=x&1;
                if(skip>=channels)skip=-1;
            }
        }
        ieee=tag==3;
        bytes=bits/8;
        if(channels<1 || channels>32 || rate<8000 || rate>384000 || align!=channels*bytes ||
            !(ieee && bits==32 || tag==1 && (bits==16 || bits==24 || bits==32)))
            throw new NotSupportedException("Unsupported render mix format.");
        // Phase-indexed low-pass filter. Preserve history across WASAPI packets.
        double bandwidth=.90*Math.Min(1.0,TargetRate/(double)rate);
        for(int p=0;p<=Phases;p++) {
            double total=0;
            for(int j=0;j<Taps;j++) {
                double x=j-(Taps/2-1)-p/(double)Phases;
                double a=x==0 ? bandwidth : Math.Sin(Math.PI*bandwidth*x)/(Math.PI*x);
                a*=.5+.5*Math.Cos(2*Math.PI*x/Taps);
                kernel[p*Taps+j]=(float)a; total+=a;
            }
            for(int j=0;j<Taps;j++)kernel[p*Taps+j]/=(float)total;
        }
    }

    void Emit(float sample) {
        if(used==output.Length)Array.Resize(ref output,output.Length*2);
        output[used++]=sample;
    }
    void ConvertSample(float mono) {
        if(rate==TargetRate){Emit(mono);return;}
        head=(head+1)&63;history[head]=mono;
        phase+=TargetRate;
        while(phase>=rate) {
            phase-=rate;
            int k=((phase*Phases+TargetRate/2)/TargetRate)*Taps;
            float sum=0;
            for(int j=0;j<Taps;j++)sum+=history[(head-j)&63]*kernel[k+j];
            Emit(sum);
        }
    }
    void Process(int frames,bool silent) {
        if(silent) {for(int i=0;i<frames;i++)ConvertSample(0);return;}
        int count=frames*channels;
        float divisor=1f/(channels-(skip>=0?1:0));
        for(int i=0;i<count;i+=channels) {
            float sum=0;
            for(int c=0;c<channels;c++) {
                if(c==skip)continue;
                if(ieee)sum+=interleaved[i+c];
                else {
                    int j=(i+c)*bytes;
                    int top=j+bytes-1;
                    int v=(raw[top]<<24)|(raw[top-1]<<16);
                    if(bytes>=3)v|=raw[top-2]<<8;
                    if(bytes==4)v|=raw[j];
                    sum+=v/2147483648f;
                }
            }
            float value=sum*divisor;
            ConvertSample(float.IsNaN(value)||float.IsInfinity(value)?0:value);
        }
    }
    public void Pump(Action<float[]> onSamples) {
        if(!started)throw new ObjectDisposedException("VerseLoopback");
        if(onSamples==null)throw new ArgumentNullException("onSamples");
        int now=Environment.TickCount;
        if(unchecked(now-nextCheck)>=0) {
            nextCheck=unchecked(now+3000);
            IDevice current;
            Check(devices.GetDefaultAudioEndpoint(0,1,out current));
            try {
                string id; Check(current.GetId(out id));
                if(!String.Equals(endpoint,id,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Default render endpoint changed.");
            } finally {Release(current);}
        }
        used=0;
        while(true) {
            uint available;
            Check(packets.GetNextPacketSize(out available));
            if(available==0)break;
            IntPtr ptr; uint frames,flags; ulong frameTime,qpc;
            int hr=packets.GetBuffer(out ptr,out frames,out flags,out frameTime,out qpc);
            if(hr==Empty)break;
            Check(hr);
            bool silent=(flags&Silent)!=0 || ptr==IntPtr.Zero;
            try {
                if(frames>(uint)rate)throw new InvalidOperationException("Invalid render packet.");
                if(!silent){
                    int count=(int)frames*channels;
                    if(ieee){
                        if(interleaved.Length<count)interleaved=new float[count];
                        Marshal.Copy(ptr,interleaved,0,count);
                    } else {
                        int len=count*bytes;
                        if(raw.Length<len)raw=new byte[len];
                        Marshal.Copy(ptr,raw,0,len);
                    }
                }
            } finally {Check(packets.ReleaseBuffer(frames));}
            if(frames==0)break;
            if((flags&Discontinuity)!=0){Array.Clear(history,0,history.Length);phase=0;}
            Process((int)frames,silent);
        }
        if(used!=0){
            var chunk=new float[used];
            Array.Copy(output,chunk,used);
            onSamples(chunk);
        }
    }
    public void Dispose() {
        if(started){started=false;try{client.Stop();}catch(COMException){}}
        Release(packets);packets=null;Release(client);client=null;Release(devices);devices=null;
        Array.Clear(raw,0,raw.Length);Array.Clear(interleaved,0,interleaved.Length);
        Array.Clear(history,0,history.Length);Array.Clear(output,0,output.Length);
    }
}
