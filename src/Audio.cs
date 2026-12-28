using System;
using System.IO;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Purrsor {
    // Poll the default playback endpoint. No microphone, keyboard hook or recording.
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class DeviceEnumerator {}
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevices {
        void EnumAudioEndpoints(int flow,uint mask,out IntPtr list);
        void GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
    }
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice {
        void Activate(ref Guid iid,int ctx,IntPtr activation,[MarshalAs(UnmanagedType.IUnknown)]out object volume);
        void OpenPropertyStore(int mode,out IntPtr props);
        void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }
    [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume {
        void RegisterControlChangeNotify(IntPtr notify);
        void UnregisterControlChangeNotify(IntPtr notify);
        void GetChannelCount(out uint channels);
        void SetMasterVolumeLevel(float db,IntPtr ctx);
        void SetMasterVolumeLevelScalar(float value,IntPtr ctx);
        void GetMasterVolumeLevel(out float db);
        void GetMasterVolumeLevelScalar(out float value);
        void SetChannelVolumeLevel(uint channel,float db,IntPtr ctx);
        void SetChannelVolumeLevelScalar(uint channel,float value,IntPtr ctx);
        void GetChannelVolumeLevel(uint channel,out float db);
        void GetChannelVolumeLevelScalar(uint channel,out float value);
        void SetMute(int mute,IntPtr ctx);
        void GetMute(out int mute);
    }
    sealed class Sound : IDisposable {
        IDevices devices;
        IVolume endpoint;
        string id;
        float level=-1;
        int mute;
        double refresh,next,last=-2;
        readonly Stream data=Assembly.GetExecutingAssembly().GetManifestResourceStream("meow");
        readonly SoundPlayer player;
        public Sound(){player=new SoundPlayer(data);player.Load();}
        public bool Available {get{return endpoint!=null;}}
        void Connect() {
            if(devices==null)devices=(IDevices)new DeviceEnumerator();
            IDevice device;
            devices.GetDefaultAudioEndpoint(0,1,out device);
            try {
                string key;device.GetId(out key);
                if(key==id && endpoint!=null)return;
                Disconnect();
                object o;Guid iid=typeof(IVolume).GUID;
                device.Activate(ref iid,23,IntPtr.Zero,out o);
                endpoint=(IVolume)o;id=key;
            } finally {Marshal.ReleaseComObject(device);}
        }
        void Disconnect(){
            if(endpoint!=null)Marshal.ReleaseComObject(endpoint);
            endpoint=null;level=-1;
        }
        internal bool Observe(float volume,int muted) {
            bool changed=level>=0 && (Math.Abs(volume-level)>.0001 || mute!=muted);
            level=volume;mute=muted;return changed;
        }
        public bool Changed(double t) {
            if(t<next)return false;
            next=t+.09;
            try {
                if(t>=refresh) { refresh=t+2.5; Connect(); }
                if(endpoint==null)return false;
                float v;int m;endpoint.GetMasterVolumeLevelScalar(out v);endpoint.GetMute(out m);
                return Observe(v,m);
            } catch(COMException){Disconnect();return false;}
        }
        public void Stop() { player.Stop(); level=-1; }
        public void Play(double t) {
            if(t-last<.60)return;
            last=t;
            try{player.Play();}catch(InvalidOperationException){}
        }
        public void Dispose() {
            Disconnect();if(devices!=null)Marshal.ReleaseComObject(devices);
            player.Dispose();data.Dispose();
        }
    }
}
