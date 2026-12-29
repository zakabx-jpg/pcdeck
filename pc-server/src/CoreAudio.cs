using System;
using System.Runtime.InteropServices;

namespace PcDeck
{
    public static class CoreAudio
    {
        private const int EDataFlowRender = 0;
        private const int ERoleMultimedia = 1;
        private const int CLSCTXAll = 23;

        private static readonly Guid CLSID_MMDeviceEnumerator = new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E");
        private static readonly Guid IID_IAudioEndpointVolume = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig]
            int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
            [PreserveSig]
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
            [PreserveSig]
            int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
            [PreserveSig]
            int RegisterEndpointNotificationCallback(IntPtr client);
            [PreserveSig]
            int UnregisterEndpointNotificationCallback(IntPtr client);
        }

        [ComImport]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig]
            int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
            [PreserveSig]
            int OpenPropertyStore(int access, out IntPtr properties);
            [PreserveSig]
            int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
            [PreserveSig]
            int GetState(out int state);
        }

        [ComImport]
        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            [PreserveSig]
            int RegisterControlChangeNotify(IntPtr notify);
            [PreserveSig]
            int UnregisterControlChangeNotify(IntPtr notify);
            [PreserveSig]
            int GetChannelCount(out int count);
            [PreserveSig]
            int SetMasterVolumeLevel(float levelDb, ref Guid context);
            [PreserveSig]
            int SetMasterVolumeLevelScalar(float level, ref Guid context);
            [PreserveSig]
            int GetMasterVolumeLevel(out float levelDb);
            [PreserveSig]
            int GetMasterVolumeLevelScalar(out float level);
            [PreserveSig]
            int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid context);
            [PreserveSig]
            int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid context);
            [PreserveSig]
            int GetChannelVolumeLevel(uint channel, out float levelDb);
            [PreserveSig]
            int GetChannelVolumeLevelScalar(uint channel, out float level);
            [PreserveSig]
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);
            [PreserveSig]
            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
            [PreserveSig]
            int GetVolumeStepInfo(out uint step, out uint stepCount);
            [PreserveSig]
            int VolumeStepUp(ref Guid context);
            [PreserveSig]
            int VolumeStepDown(ref Guid context);
            [PreserveSig]
            int QueryHardwareSupport(out uint mask);
            [PreserveSig]
            int GetVolumeRange(out float minDb, out float maxDb, out float incDb);
        }

        private static IAudioEndpointVolume OpenEndpoint()
        {
            object enumeratorObj = null;
            IMMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            object endpointObj = null;
            try
            {
                enumeratorObj = Activator.CreateInstance(Type.GetTypeFromCLSID(CLSID_MMDeviceEnumerator));
                enumerator = (IMMDeviceEnumerator)enumeratorObj;
                int hr = enumerator.GetDefaultAudioEndpoint(EDataFlowRender, ERoleMultimedia, out device);
                if (hr < 0 || device == null)
                    throw new ActionFailedException("Не удалось найти устройство воспроизведения звука на ПК");
                Guid iid = IID_IAudioEndpointVolume;
                hr = device.Activate(ref iid, CLSCTXAll, IntPtr.Zero, out endpointObj);
                if (hr < 0 || endpointObj == null)
                    throw new ActionFailedException("Не удалось получить доступ к системной громкости");
                IAudioEndpointVolume endpoint = (IAudioEndpointVolume)endpointObj;
                endpointObj = null;
                return endpoint;
            }
            catch (ActionFailedException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new ActionFailedException("Служба звука Windows недоступна: " + ex.Message);
            }
            finally
            {
                Release(device);
                Release(enumerator);
                Release(enumeratorObj);
                Release(endpointObj);
            }
        }

        private static void Release(object o)
        {
            if (o == null) return;
            try
            {
                if (Marshal.IsComObject(o)) Marshal.FinalReleaseComObject(o);
            }
            catch
            {
            }
        }

        private static void Check(int hr, string message)
        {
            if (hr < 0)
                throw new ActionFailedException(message + " (0x" + hr.ToString("X8") + ")");
        }

        private static int ToPercent(float scalar, int fallback)
        {
            if (float.IsNaN(scalar) || float.IsInfinity(scalar))
                throw new ActionFailedException("Не удалось прочитать громкость");
            int percent = (int)Math.Round(scalar * 100.0, MidpointRounding.AwayFromZero);
            if (percent < 0) percent = 0;
            if (percent > 100) percent = 100;
            return percent;
        }

        public static void GetState(out int volume, out bool muted)
        {
            IAudioEndpointVolume ep = null;
            try
            {
                ep = OpenEndpoint();
                ReadState(ep, out volume, out muted);
            }
            finally
            {
                Release(ep);
            }
        }

        public static void SetLevel(int level, out int volume, out bool muted)
        {
            if (level < 0) level = 0;
            if (level > 100) level = 100;
            IAudioEndpointVolume ep = null;
            try
            {
                ep = OpenEndpoint();
                Guid ctx = Guid.Empty;
                int hr = ep.SetMasterVolumeLevelScalar(level / 100f, ref ctx);
                Check(hr, "Не удалось изменить громкость");
                if (level > 0)
                {
                    bool isMuted;
                    hr = ep.GetMute(out isMuted);
                    if (hr >= 0 && isMuted)
                    {
                        ep.SetMute(false, ref ctx);
                    }
                }
                ReadState(ep, out volume, out muted);
            }
            finally
            {
                Release(ep);
            }
        }

        public static void ToggleMute(out int volume, out bool muted)
        {
            IAudioEndpointVolume ep = null;
            try
            {
                ep = OpenEndpoint();
                bool isMuted;
                int hr = ep.GetMute(out isMuted);
                Check(hr, "Не удалось прочитать состояние звука");
                Guid ctx = Guid.Empty;
                hr = ep.SetMute(!isMuted, ref ctx);
                Check(hr, "Не удалось изменить состояние звука");
                ReadState(ep, out volume, out muted);
            }
            finally
            {
                Release(ep);
            }
        }

        private static void ReadState(IAudioEndpointVolume ep, out int volume, out bool muted)
        {
            float scalar;
            int hr = ep.GetMasterVolumeLevelScalar(out scalar);
            Check(hr, "Не удалось прочитать громкость");
            hr = ep.GetMute(out muted);
            Check(hr, "Не удалось прочитать состояние звука");
            volume = ToPercent(scalar, 0);
        }
    }
}
