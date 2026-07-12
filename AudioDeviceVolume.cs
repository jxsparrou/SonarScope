using System;
using System.Runtime.InteropServices;

// Windows CoreAudio API COM Interop to query/set master volume of physical audio endpoints
public static class AudioDeviceVolume
{
    [ComImport]
    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumeratorCom { }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr ppDevices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
        int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, out IntPtr ppInterface);
    }

    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr pNotify);
        int UnregisterControlChangeNotify(IntPtr pNotify);
        int GetChannelCount(out uint pnChannelCount);
        int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
        int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
        int GetMasterVolumeLevel(out float pfLevelDB);
        int GetMasterVolumeLevelScalar(out float pfLevel);
        int SetMute(bool bMute, ref Guid pguidEventContext);
        int GetMute(out bool pbMute);
    }

    public static float GetDeviceVolume(string deviceId)
    {
        IMMDeviceEnumerator enumerator = null;
        IMMDevice device = null;
        IntPtr pInterface = IntPtr.Zero;
        try
        {
            enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
            int hr = enumerator.GetDevice(deviceId, out device);
            if (hr != 0) return -1f;
            
            Guid iid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
            hr = device.Activate(ref iid, 1, IntPtr.Zero, out pInterface);
            if (hr != 0) return -1f;
            
            IAudioEndpointVolume volume = (IAudioEndpointVolume)Marshal.GetObjectForIUnknown(pInterface);
            float level;
            volume.GetMasterVolumeLevelScalar(out level);
            return level;
        }
        catch
        {
            return -1f;
        }
        finally
        {
            if (pInterface != IntPtr.Zero) Marshal.Release(pInterface);
            if (device != null) Marshal.ReleaseComObject(device);
            if (enumerator != null) Marshal.ReleaseComObject(enumerator);
        }
    }

    public static void SetDeviceVolume(string deviceId, float level)
    {
        IMMDeviceEnumerator enumerator = null;
        IMMDevice device = null;
        IntPtr pInterface = IntPtr.Zero;
        try
        {
            enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
            int hr = enumerator.GetDevice(deviceId, out device);
            if (hr != 0) return;
            
            Guid iid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
            hr = device.Activate(ref iid, 1, IntPtr.Zero, out pInterface);
            if (hr != 0) return;
            
            IAudioEndpointVolume volume = (IAudioEndpointVolume)Marshal.GetObjectForIUnknown(pInterface);
            Guid eventContext = Guid.Empty;
            volume.SetMasterVolumeLevelScalar(level, ref eventContext);
        }
        catch { }
        finally
        {
            if (pInterface != IntPtr.Zero) Marshal.Release(pInterface);
            if (device != null) Marshal.ReleaseComObject(device);
            if (enumerator != null) Marshal.ReleaseComObject(enumerator);
        }
    }

    public static bool GetDeviceMute(string deviceId)
    {
        IMMDeviceEnumerator enumerator = null;
        IMMDevice device = null;
        IntPtr pInterface = IntPtr.Zero;
        try
        {
            enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
            int hr = enumerator.GetDevice(deviceId, out device);
            if (hr != 0) return false;
            
            Guid iid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
            hr = device.Activate(ref iid, 1, IntPtr.Zero, out pInterface);
            if (hr != 0) return false;
            
            IAudioEndpointVolume volume = (IAudioEndpointVolume)Marshal.GetObjectForIUnknown(pInterface);
            bool mute;
            volume.GetMute(out mute);
            return mute;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (pInterface != IntPtr.Zero) Marshal.Release(pInterface);
            if (device != null) Marshal.ReleaseComObject(device);
            if (enumerator != null) Marshal.ReleaseComObject(enumerator);
        }
    }

    public static void SetDeviceMute(string deviceId, bool mute)
    {
        IMMDeviceEnumerator enumerator = null;
        IMMDevice device = null;
        IntPtr pInterface = IntPtr.Zero;
        try
        {
            enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
            int hr = enumerator.GetDevice(deviceId, out device);
            if (hr != 0) return;
            
            Guid iid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
            hr = device.Activate(ref iid, 1, IntPtr.Zero, out pInterface);
            if (hr != 0) return;
            
            IAudioEndpointVolume volume = (IAudioEndpointVolume)Marshal.GetObjectForIUnknown(pInterface);
            Guid eventContext = Guid.Empty;
            volume.SetMute(mute, ref eventContext);
        }
        catch { }
        finally
        {
            if (pInterface != IntPtr.Zero) Marshal.Release(pInterface);
            if (device != null) Marshal.ReleaseComObject(device);
            if (enumerator != null) Marshal.ReleaseComObject(enumerator);
        }
    }
}
