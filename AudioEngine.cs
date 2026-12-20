using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace KeyHUD
{
    public class AudioDeviceInfo
    {
        public string Id;
        public string Name;
        public bool IsDefault;
        public override string ToString() { return IsDefault ? (Name + " (Default)") : Name; }
    }

    public class StandaloneAudioEngine : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct PROPERTYKEY { public Guid fmtid; public uint pid; }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPVARIANT
        {
            public ushort vt;
            public ushort r1, r2, r3;
            public IntPtr p1;
            public IntPtr p2;
        }

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT pvar);

        [DllImport("ole32.dll")]
        private static extern void CoTaskMemFree(IntPtr pv);

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorClass { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, uint dwStateMask, out IMMDeviceCollection ppDevices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
            [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out uint pcDevices);
            [PreserveSig] int Item(uint nDevice, out IMMDevice ppDevice);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, uint dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            [PreserveSig] int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
        }

        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            [PreserveSig] int GetCount(out uint cProps);
            [PreserveSig] int GetAt(uint iProp, out PROPERTYKEY pkey);
            [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
        }

        [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioClient
        {
            [PreserveSig] int Initialize(int ShareMode, uint StreamFlags, long hnsBufferDuration, long hnsPeriodicity, IntPtr pFormat, IntPtr AudioSessionGuid);
            [PreserveSig] int GetBufferSize(out uint pNumBufferFrames);
            [PreserveSig] int GetStreamLatency(out long phnsLatency);
            [PreserveSig] int GetCurrentPadding(out uint pNumPaddingFrames);
            [PreserveSig] int IsFormatSupported(int ShareMode, IntPtr pFormat, out IntPtr ppClosestMatch);
            [PreserveSig] int GetMixFormat(out IntPtr ppDeviceFormat);
            [PreserveSig] int GetDevicePeriod(out long phnsDefaultDevicePeriod, out long phnsMinimumDevicePeriod);
            [PreserveSig] int Start();
            [PreserveSig] int Stop();
            [PreserveSig] int Reset();
            [PreserveSig] int SetEventHandle(IntPtr eventHandle);
            [PreserveSig] int GetService(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
        }

        [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioRenderClient
        {
            [PreserveSig] int GetBuffer(uint NumFramesRequested, out IntPtr ppData);
            [PreserveSig] int ReleaseBuffer(uint NumFramesWritten, uint dwFlags);
        }

        [ComImport, Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFAttributes
        {
            [PreserveSig] int GetItem(ref Guid guidKey, IntPtr pValue);
            [PreserveSig] int GetItemType(ref Guid guidKey, out int pType);
            [PreserveSig] int CompareItem(ref Guid guidKey, IntPtr Value, out bool pbResult);
            [PreserveSig] int Compare(IMFAttributes pTheirs, int MatchType, out bool pbResult);
            [PreserveSig] int GetUINT32(ref Guid guidKey, out uint punValue);
            [PreserveSig] int GetUINT64(ref Guid guidKey, out ulong punValue);
            [PreserveSig] int GetDouble(ref Guid guidKey, out double pfValue);
            [PreserveSig] int GetGUID(ref Guid guidKey, out Guid pguidValue);
            [PreserveSig] int GetStringLength(ref Guid guidKey, out uint pcchLength);
            [PreserveSig] int GetString(ref Guid guidKey, IntPtr pwszValue, uint cchBufSize, out uint pcchLength);
            [PreserveSig] int GetAllocatedString(ref Guid guidKey, out IntPtr ppwszValue, out uint pcchLength);
            [PreserveSig] int GetBlobSize(ref Guid guidKey, out uint pcbBlobSize);
            [PreserveSig] int GetBlob(ref Guid guidKey, IntPtr pBuf, uint cbBufSize, out uint pcbBlobSize);
            [PreserveSig] int GetAllocatedBlob(ref Guid guidKey, out IntPtr ppBuf, out uint pcbSize);
            [PreserveSig] int GetUnknown(ref Guid guidKey, ref Guid riid, out IntPtr ppv);
            [PreserveSig] int SetItem(ref Guid guidKey, IntPtr Value);
            [PreserveSig] int DeleteItem(ref Guid guidKey);
            [PreserveSig] int DeleteAllItems();
            [PreserveSig] int SetUINT32(ref Guid guidKey, uint unValue);
            [PreserveSig] int SetUINT64(ref Guid guidKey, ulong unValue);
            [PreserveSig] int SetDouble(ref Guid guidKey, double fValue);
            [PreserveSig] int SetGUID(ref Guid guidKey, ref Guid guidValue);
            [PreserveSig] int SetString(ref Guid guidKey, [MarshalAs(UnmanagedType.LPWStr)] string wszValue);
            [PreserveSig] int SetBlob(ref Guid guidKey, IntPtr pBuf, uint cbBufSize);
            [PreserveSig] int SetUnknown(ref Guid guidKey, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
            [PreserveSig] int LockStore();
            [PreserveSig] int UnlockStore();
            [PreserveSig] int GetCount(out uint pcItems);
            [PreserveSig] int GetItemByIndex(uint unIndex, out Guid pguidKey, IntPtr pValue);
            [PreserveSig] int CopyAllItems(IMFAttributes pDest);
        }

        [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFMediaType : IMFAttributes
        {
            [PreserveSig] new int GetItem(ref Guid guidKey, IntPtr pValue);
            [PreserveSig] new int GetItemType(ref Guid guidKey, out int pType);
            [PreserveSig] new int CompareItem(ref Guid guidKey, IntPtr Value, out bool pbResult);
            [PreserveSig] new int Compare(IMFAttributes pTheirs, int MatchType, out bool pbResult);
            [PreserveSig] new int GetUINT32(ref Guid guidKey, out uint punValue);
            [PreserveSig] new int GetUINT64(ref Guid guidKey, out ulong punValue);
            [PreserveSig] new int GetDouble(ref Guid guidKey, out double pfValue);
            [PreserveSig] new int GetGUID(ref Guid guidKey, out Guid pguidValue);
            [PreserveSig] new int GetStringLength(ref Guid guidKey, out uint pcchLength);
            [PreserveSig] new int GetString(ref Guid guidKey, IntPtr pwszValue, uint cchBufSize, out uint pcchLength);
            [PreserveSig] new int GetAllocatedString(ref Guid guidKey, out IntPtr ppwszValue, out uint pcchLength);
            [PreserveSig] new int GetBlobSize(ref Guid guidKey, out uint pcbBlobSize);
            [PreserveSig] new int GetBlob(ref Guid guidKey, IntPtr pBuf, uint cbBufSize, out uint pcbBlobSize);
            [PreserveSig] new int GetAllocatedBlob(ref Guid guidKey, out IntPtr ppBuf, out uint pcbSize);
            [PreserveSig] new int GetUnknown(ref Guid guidKey, ref Guid riid, out IntPtr ppv);
            [PreserveSig] new int SetItem(ref Guid guidKey, IntPtr Value);
            [PreserveSig] new int DeleteItem(ref Guid guidKey);
            [PreserveSig] new int DeleteAllItems();
            [PreserveSig] new int SetUINT32(ref Guid guidKey, uint unValue);
            [PreserveSig] new int SetUINT64(ref Guid guidKey, ulong unValue);
            [PreserveSig] new int SetDouble(ref Guid guidKey, double fValue);
            [PreserveSig] new int SetGUID(ref Guid guidKey, ref Guid guidValue);
            [PreserveSig] new int SetString(ref Guid guidKey, [MarshalAs(UnmanagedType.LPWStr)] string wszValue);
            [PreserveSig] new int SetBlob(ref Guid guidKey, IntPtr pBuf, uint cbBufSize);
            [PreserveSig] new int SetUnknown(ref Guid guidKey, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
            [PreserveSig] new int LockStore();
            [PreserveSig] new int UnlockStore();
            [PreserveSig] new int GetCount(out uint pcItems);
            [PreserveSig] new int GetItemByIndex(uint unIndex, out Guid pguidKey, IntPtr pValue);
            [PreserveSig] new int CopyAllItems(IMFAttributes pDest);
            [PreserveSig] int GetMajorType(out Guid pguidMajorType);
            [PreserveSig] int IsCompressedFormat(out bool pfCompressed);
            [PreserveSig] int IsEqual(IMFMediaType pIMediaType, out uint pdwFlags);
            [PreserveSig] int GetRepresentation(Guid guidRepresentation, out IntPtr ppvRepresentation);
            [PreserveSig] int FreeRepresentation(Guid guidRepresentation, IntPtr pvRepresentation);
        }

        [ComImport, Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFSourceReader
        {
            [PreserveSig] int GetStreamSelection(uint dwStreamIndex, out bool pfSelected);
            [PreserveSig] int SetStreamSelection(uint dwStreamIndex, bool fSelected);
            [PreserveSig] int GetNativeMediaType(uint dwStreamIndex, uint dwMediaTypeIndex, out IMFMediaType ppMediaType);
            [PreserveSig] int GetCurrentMediaType(uint dwStreamIndex, out IMFMediaType ppMediaType);
            [PreserveSig] int SetCurrentMediaType(uint dwStreamIndex, IntPtr pdwReserved, IMFMediaType pMediaType);
            [PreserveSig] int SetCurrentPosition(ref Guid guidTimeFormat, IntPtr varPosition);
            [PreserveSig] int ReadSample(uint dwStreamIndex, uint dwControlFlags, out uint pdwActualStreamIndex, out uint pdwStreamFlags, out long pllTimestamp, out IMFSample ppSample);
        }

        [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFSample : IMFAttributes
        {
            [PreserveSig] new int GetItem(ref Guid guidKey, IntPtr pValue);
            [PreserveSig] new int GetItemType(ref Guid guidKey, out int pType);
            [PreserveSig] new int CompareItem(ref Guid guidKey, IntPtr Value, out bool pbResult);
            [PreserveSig] new int Compare(IMFAttributes pTheirs, int MatchType, out bool pbResult);
            [PreserveSig] new int GetUINT32(ref Guid guidKey, out uint punValue);
            [PreserveSig] new int GetUINT64(ref Guid guidKey, out ulong punValue);
            [PreserveSig] new int GetDouble(ref Guid guidKey, out double pfValue);
            [PreserveSig] new int GetGUID(ref Guid guidKey, out Guid pguidValue);
            [PreserveSig] new int GetStringLength(ref Guid guidKey, out uint pcchLength);
            [PreserveSig] new int GetString(ref Guid guidKey, IntPtr pwszValue, uint cchBufSize, out uint pcchLength);
            [PreserveSig] new int GetAllocatedString(ref Guid guidKey, out IntPtr ppwszValue, out uint pcchLength);
            [PreserveSig] new int GetBlobSize(ref Guid guidKey, out uint pcbBlobSize);
            [PreserveSig] new int GetBlob(ref Guid guidKey, IntPtr pBuf, uint cbBufSize, out uint pcbBlobSize);
            [PreserveSig] new int GetAllocatedBlob(ref Guid guidKey, out IntPtr ppBuf, out uint pcbSize);
            [PreserveSig] new int GetUnknown(ref Guid guidKey, ref Guid riid, out IntPtr ppv);
            [PreserveSig] new int SetItem(ref Guid guidKey, IntPtr Value);
            [PreserveSig] new int DeleteItem(ref Guid guidKey);
            [PreserveSig] new int DeleteAllItems();
            [PreserveSig] new int SetUINT32(ref Guid guidKey, uint unValue);
            [PreserveSig] new int SetUINT64(ref Guid guidKey, ulong unValue);
            [PreserveSig] new int SetDouble(ref Guid guidKey, double fValue);
            [PreserveSig] new int SetGUID(ref Guid guidKey, ref Guid guidValue);
            [PreserveSig] new int SetString(ref Guid guidKey, [MarshalAs(UnmanagedType.LPWStr)] string wszValue);
            [PreserveSig] new int SetBlob(ref Guid guidKey, IntPtr pBuf, uint cbBufSize);
            [PreserveSig] new int SetUnknown(ref Guid guidKey, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
            [PreserveSig] new int LockStore();
            [PreserveSig] new int UnlockStore();
            [PreserveSig] new int GetCount(out uint pcItems);
            [PreserveSig] new int GetItemByIndex(uint unIndex, out Guid pguidKey, IntPtr pValue);
            [PreserveSig] new int CopyAllItems(IMFAttributes pDest);
            [PreserveSig] int GetSampleFlags(out uint pdwSampleFlags);
            [PreserveSig] int SetSampleFlags(uint dwSampleFlags);
            [PreserveSig] int GetSampleTime(out long phnsSampleTime);
            [PreserveSig] int SetSampleTime(long hnsSampleTime);
            [PreserveSig] int GetSampleDuration(out long phnsSampleDuration);
            [PreserveSig] int SetSampleDuration(long hnsSampleDuration);
            [PreserveSig] int GetBufferCount(out uint pdwBufferCount);
            [PreserveSig] int GetBufferByIndex(uint dwIndex, out IMFMediaBuffer ppBuffer);
            [PreserveSig] int ConvertToContiguousBuffer(out IMFMediaBuffer ppBuffer);
        }

        [ComImport, Guid("045FA593-8799-42b8-BC8D-8968C6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFMediaBuffer
        {
            [PreserveSig] int Lock(out IntPtr ppbBuffer, out uint pcbMaxLength, out uint pcbCurrentLength);
            [PreserveSig] int Unlock();
            [PreserveSig] int GetCurrentLength(out uint pcbCurrentLength);
        }

        [DllImport("mfplat.dll")] private static extern int MFStartup(uint Version, uint dwFlags);
        [DllImport("mfplat.dll")] private static extern int MFShutdown();
        [DllImport("mfplat.dll")] private static extern int MFCreateMediaType(out IMFMediaType ppMFType);
        [DllImport("mfreadwrite.dll")] private static extern int MFCreateSourceReaderFromURL([MarshalAs(UnmanagedType.LPWStr)] string pwszURL, IntPtr pAttributes, out IMFSourceReader ppSourceReader);

        private static readonly Guid IID_IAudioClient = new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2");
        private static readonly Guid IID_IAudioRenderClient = new Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2");
        private static readonly Guid MF_MT_MAJOR_TYPE = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        private static readonly Guid MFMediaType_Audio = new Guid("73647561-0000-0010-8000-00aa00389b71");
        private static readonly Guid MF_MT_SUBTYPE = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        private static readonly Guid MFAudioFormat_Float = new Guid("00000003-0000-0010-8000-00aa00389b71");
        private static readonly Guid MF_MT_AUDIO_NUM_CHANNELS = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
        private static readonly Guid MF_MT_AUDIO_SAMPLES_PER_SECOND = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
        private static readonly Guid MF_MT_AUDIO_BITS_PER_SAMPLE = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
        private static PROPERTYKEY PKEY_Device_FriendlyName = new PROPERTYKEY { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };

        private class PlaybackSession
        {
            public volatile bool Cancelled;
            public int ActiveStreams;
            public Action OnNaturalComplete;
        }

        private readonly object _lock = new object();
        private readonly Dictionary<string, float> _autoLevelCache = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private bool _mfStarted;
        private PlaybackSession _currentSession;
        private volatile float _currentPeak;
        private volatile bool _isPlaying;

        public float CurrentPeak { get { return _currentPeak; } }
        public bool IsPlaying { get { return _isPlaying; } }

        public StandaloneAudioEngine()
        {
            try
            {
                if (MFStartup(0x00020070u, 0u) == 0)
                    _mfStarted = true;
            }
            catch { }
        }

        public static List<AudioDeviceInfo> ListPlaybackDevices()
        {
            var list = new List<AudioDeviceInfo>();
            IMMDeviceEnumerator en = null;
            IMMDeviceCollection col = null;
            string defaultId = "";
            try
            {
                en = (IMMDeviceEnumerator)(new MMDeviceEnumeratorClass());
                IMMDevice defDev = null;
                try
                {
                    if (en.GetDefaultAudioEndpoint(0, 0, out defDev) == 0 && defDev != null)
                        defDev.GetId(out defaultId);
                }
                catch { }
                finally { if (defDev != null) Marshal.ReleaseComObject(defDev); }

                if (en.EnumAudioEndpoints(0, 1, out col) != 0 || col == null) return list;
                uint count = 0;
                col.GetCount(out count);
                for (uint i = 0; i < count; i++)
                {
                    IMMDevice dev = null;
                    IPropertyStore ps = null;
                    try
                    {
                        if (col.Item(i, out dev) != 0 || dev == null) continue;
                        string id = "";
                        dev.GetId(out id);
                        string name = "(Audio Device)";
                        if (dev.OpenPropertyStore(0, out ps) == 0 && ps != null)
                        {
                            PROPVARIANT pv;
                            if (ps.GetValue(ref PKEY_Device_FriendlyName, out pv) == 0)
                            {
                                if (pv.vt == 31 && pv.p1 != IntPtr.Zero)
                                    name = Marshal.PtrToStringUni(pv.p1);
                                PropVariantClear(ref pv);
                            }
                        }
                        list.Add(new AudioDeviceInfo
                        {
                            Id = id ?? "",
                            Name = name ?? "(Audio Device)",
                            IsDefault = !string.IsNullOrEmpty(defaultId) && string.Equals(id, defaultId, StringComparison.OrdinalIgnoreCase)
                        });
                    }
                    catch { }
                    finally
                    {
                        if (ps != null) Marshal.ReleaseComObject(ps);
                        if (dev != null) Marshal.ReleaseComObject(dev);
                    }
                }
            }
            catch { }
            finally
            {
                if (col != null) Marshal.ReleaseComObject(col);
                if (en != null) Marshal.ReleaseComObject(en);
            }
            return list;
        }

        public static string AutoDetectVirtualMicDeviceId()
        {
            var devs = ListPlaybackDevices();
            string[] preferred = { "cable input", "cable-a input", "voicemeeter input", "voicemeeter vaio", "vb-audio", "virtual cable" };
            foreach (string kw in preferred)
            {
                var found = devs.FirstOrDefault(d => d.Name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0);
                if (found != null) return found.Id;
            }
            return "";
        }

        public static bool IsDeviceAvailable(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId)) return false;
            return ListPlaybackDevices().Any(d => string.Equals(d.Id, deviceId, StringComparison.OrdinalIgnoreCase));
        }

        public void StopAll()
        {
            lock (_lock)
            {
                if (_currentSession != null)
                {
                    _currentSession.Cancelled = true;
                    _currentSession = null;
                }
                _isPlaying = false;
                _currentPeak = 0f;
            }
        }

        private static float SoftLimit(float x)
        {
            float ax = x < 0f ? -x : x;
            if (ax <= 0.80f) return x;
            float limited = 0.80f + 0.17f * (float)Math.Tanh((ax - 0.80f) / 0.17f);
            return x < 0f ? -limited : limited;
        }

        private string GetAutoLevelCacheKey(string filePath)
        {
            try
            {
                var fi = new FileInfo(filePath);
                if (fi.Exists)
                    return filePath + "|" + fi.Length + "|" + fi.LastWriteTimeUtc.Ticks;
            }
            catch { }
            return filePath;
        }

        private bool TryGetCachedAutoLevelGain(string filePath, out float gain)
        {
            string key = GetAutoLevelCacheKey(filePath);
            lock (_lock)
            {
                return _autoLevelCache.TryGetValue(key, out gain);
            }
        }

        private float ComputeAutoLevelGain(string filePath)
        {
            string key = GetAutoLevelCacheKey(filePath);
            lock (_lock)
            {
                float cached;
                if (_autoLevelCache.TryGetValue(key, out cached))
                    return cached;
            }

            float computed = 1.0f;
            IMFSourceReader reader = null;
            IMFMediaType mediaType = null;
            try
            {
                if (MFCreateSourceReaderFromURL(filePath, IntPtr.Zero, out reader) == 0 && reader != null &&
                    MFCreateMediaType(out mediaType) == 0 && mediaType != null)
                {
                    Guid kMajor = MF_MT_MAJOR_TYPE, vAudio = MFMediaType_Audio;
                    Guid kSub = MF_MT_SUBTYPE, vFloat = MFAudioFormat_Float;
                    mediaType.SetGUID(ref kMajor, ref vAudio);
                    mediaType.SetGUID(ref kSub, ref vFloat);

                    if (reader.SetCurrentMediaType(0xFFFFFFFDu, IntPtr.Zero, mediaType) == 0)
                    {
                        double sumSq = 0.0;
                        long activeSamples = 0;
                        long totalRead = 0;
                        const long maxFloatsToScan = 1152000; // ~12s of 48kHz stereo
                        float[] bufArr = new float[0];

                        while (totalRead < maxFloatsToScan)
                        {
                            uint actualIdx, flags;
                            long ts;
                            IMFSample sample = null;
                            int hr = reader.ReadSample(0xFFFFFFFDu, 0, out actualIdx, out flags, out ts, out sample);
                            if (hr != 0 || (flags & 2) != 0)
                            {
                                if (sample != null) Marshal.ReleaseComObject(sample);
                                break;
                            }
                            if (sample == null) continue;

                            IMFMediaBuffer buf = null;
                            try
                            {
                                if (sample.ConvertToContiguousBuffer(out buf) != 0 || buf == null) continue;
                                IntPtr pSrc;
                                uint maxLen, curLen;
                                if (buf.Lock(out pSrc, out maxLen, out curLen) != 0) continue;
                                try
                                {
                                    int count = (int)(curLen / 4);
                                    if (count <= 0) continue;
                                    if (bufArr.Length < count) bufArr = new float[count];
                                    Marshal.Copy(pSrc, bufArr, 0, count);
                                    for (int i = 0; i < count; i++)
                                    {
                                        float v = bufArr[i];
                                        float av = v < 0f ? -v : v;
                                        if (av > 0.01f)
                                        {
                                            sumSq += (double)v * v;
                                            activeSamples++;
                                        }
                                    }
                                    totalRead += count;
                                }
                                finally
                                {
                                    buf.Unlock();
                                }
                            }
                            finally
                            {
                                if (buf != null) Marshal.ReleaseComObject(buf);
                                Marshal.ReleaseComObject(sample);
                            }
                        }

                        if (activeSamples >= 64)
                        {
                            float activeRms = (float)Math.Sqrt(sumSq / activeSamples);
                            if (activeRms >= 0.005f)
                            {
                                // Target ~-13 dBFS active RMS so quiet clips clear Discord/VRChat mic gates cleanly
                                computed = Math.Max(1.0f, Math.Min(3.2f, 0.22f / activeRms));
                            }
                        }
                    }
                }
            }
            catch { computed = 1.0f; }
            finally
            {
                if (mediaType != null) Marshal.ReleaseComObject(mediaType);
                if (reader != null) Marshal.ReleaseComObject(reader);
            }

            lock (_lock)
            {
                _autoLevelCache[key] = computed;
            }
            return computed;
        }

        public void PlayDual(string filePath, string localDeviceId, float localGain, string remoteDeviceId, float remoteGain, Action onFinished)
        {
            PlayDual(filePath, localDeviceId, localGain, remoteDeviceId, remoteGain, false, onFinished);
        }

        public void PlayDual(string filePath, string localDeviceId, float localGain, string remoteDeviceId, float remoteGain, bool autoLevelRemote, Action onFinished)
        {
            if (string.IsNullOrWhiteSpace(filePath)) return;
            string winPath = filePath.Replace('/', '\\');
            if (!File.Exists(winPath)) return;

            // Tuple: (deviceId, gain, reportPeak, isRemote)
            var targets = new List<Tuple<string, float, bool, bool>>();
            // Local output: empty string means Windows Default Playback Device
            if (localGain > 0.005f)
                targets.Add(Tuple.Create(localDeviceId ?? "", localGain, true, false));

            // Remote / Virtual Mic output (only if configured and distinct from local)
            bool hasRemote = !string.IsNullOrWhiteSpace(remoteDeviceId) && remoteGain > 0.005f;
            bool remoteIncluded = false;
            if (hasRemote)
            {
                string resolvedLocal = localDeviceId;
                if (string.IsNullOrWhiteSpace(resolvedLocal))
                {
                    var def = ListPlaybackDevices().FirstOrDefault(d => d.IsDefault);
                    if (def != null) resolvedLocal = def.Id;
                }
                if (!string.Equals(resolvedLocal, remoteDeviceId, StringComparison.OrdinalIgnoreCase))
                {
                    targets.Add(Tuple.Create(remoteDeviceId, remoteGain, targets.Count == 0, true));
                    remoteIncluded = true;
                }
            }

            if (targets.Count == 0) return;

            var session = new PlaybackSession
            {
                ActiveStreams = targets.Count,
                OnNaturalComplete = onFinished
            };

            lock (_lock)
            {
                if (_currentSession != null) _currentSession.Cancelled = true;
                _currentSession = session;
                _isPlaying = true;
                _currentPeak = 0f;
            }

            Action<float> launchStreams = (remoteAutoBoost) =>
            {
                foreach (var t in targets)
                {
                    string devId = t.Item1;
                    float gain = t.Item4 ? Math.Min(6.0f, t.Item2 * remoteAutoBoost) : t.Item2;
                    bool reportPeak = t.Item3;
                    var th = new Thread(() => RunWasapiStream(winPath, devId, gain, reportPeak, session))
                    {
                        IsBackground = true
                    };
                    th.SetApartmentState(ApartmentState.MTA);
                    th.Start();
                }
            };

            if (remoteIncluded && autoLevelRemote)
            {
                float cachedBoost;
                if (TryGetCachedAutoLevelGain(winPath, out cachedBoost))
                {
                    launchStreams(cachedBoost);
                }
                else
                {
                    var prep = new Thread(() =>
                    {
                        float boost = ComputeAutoLevelGain(winPath);
                        if (session.Cancelled)
                        {
                            lock (_lock)
                            {
                                if (_currentSession == session)
                                {
                                    _isPlaying = false;
                                    _currentPeak = 0f;
                                    _currentSession = null;
                                }
                            }
                            return;
                        }
                        launchStreams(boost);
                    })
                    {
                        IsBackground = true
                    };
                    prep.SetApartmentState(ApartmentState.MTA);
                    prep.Start();
                }
            }
            else
            {
                launchStreams(1.0f);
            }
        }

        public void PlayLocalOnly(string filePath, string localDeviceId, float localGain, Action onFinished)
        {
            PlayDual(filePath, localDeviceId, localGain, null, 0f, onFinished);
        }

        private void RunWasapiStream(string filePath, string deviceId, float gain, bool reportPeak, PlaybackSession session)
        {
            IMMDeviceEnumerator en = null;
            IMMDevice dev = null;
            IAudioClient client = null;
            IAudioRenderClient render = null;
            IMFSourceReader reader = null;
            IMFMediaType mediaType = null;
            IntPtr pwfx = IntPtr.Zero;

            try
            {
                en = (IMMDeviceEnumerator)(new MMDeviceEnumeratorClass());
                int hr;
                if (string.IsNullOrWhiteSpace(deviceId))
                    hr = en.GetDefaultAudioEndpoint(0, 0, out dev);
                else
                    hr = en.GetDevice(deviceId, out dev);

                if (hr != 0 || dev == null) return;

                Guid iidClient = IID_IAudioClient;
                object cliObj;
                if (dev.Activate(ref iidClient, 23, IntPtr.Zero, out cliObj) != 0 || cliObj == null) return;
                client = (IAudioClient)cliObj;

                if (client.GetMixFormat(out pwfx) != 0 || pwfx == IntPtr.Zero) return;

                ushort wTag = (ushort)Marshal.ReadInt16(pwfx, 0);
                ushort channels = (ushort)Marshal.ReadInt16(pwfx, 2);
                uint sampleRate = (uint)Marshal.ReadInt32(pwfx, 4);
                ushort bitsPerSample = (ushort)Marshal.ReadInt16(pwfx, 14);
                ushort cbSize = (ushort)Marshal.ReadInt16(pwfx, 16);

                bool isFloat = (wTag == 3);
                if (wTag == 0xFFFE && cbSize >= 22)
                {
                    byte[] gBytes = new byte[16];
                    Marshal.Copy(IntPtr.Add(pwfx, 24), gBytes, 0, 16);
                    var subFmt = new Guid(gBytes);
                    isFloat = (subFmt == MFAudioFormat_Float);
                }

                // Initialize WASAPI Shared Mode (100ms buffer)
                if (client.Initialize(0, 0, 1000000L, 0, pwfx, IntPtr.Zero) != 0) return;

                uint bufferFrames = 0;
                client.GetBufferSize(out bufferFrames);
                if (bufferFrames == 0) return;

                Guid iidRender = IID_IAudioRenderClient;
                object renObj;
                if (client.GetService(ref iidRender, out renObj) != 0 || renObj == null) return;
                render = (IAudioRenderClient)renObj;

                // Open MediaFoundation SourceReader configured to exact WASAPI MixFormat (float PCM)
                if (MFCreateSourceReaderFromURL(filePath, IntPtr.Zero, out reader) != 0 || reader == null) return;
                if (MFCreateMediaType(out mediaType) != 0 || mediaType == null) return;

                Guid kMajor = MF_MT_MAJOR_TYPE, vAudio = MFMediaType_Audio;
                Guid kSub = MF_MT_SUBTYPE, vFloat = MFAudioFormat_Float;
                Guid kCh = MF_MT_AUDIO_NUM_CHANNELS, kSr = MF_MT_AUDIO_SAMPLES_PER_SECOND, kBps = MF_MT_AUDIO_BITS_PER_SAMPLE;
                mediaType.SetGUID(ref kMajor, ref vAudio);
                mediaType.SetGUID(ref kSub, ref vFloat);
                mediaType.SetUINT32(ref kCh, channels);
                mediaType.SetUINT32(ref kSr, sampleRate);
                mediaType.SetUINT32(ref kBps, 32);

                if (reader.SetCurrentMediaType(0xFFFFFFFDu, IntPtr.Zero, mediaType) != 0) return;

                if (client.Start() != 0) return;

                int fadeInTotal = (int)Math.Max(1, sampleRate / 200); // 5ms anti-pop fade-in
                int fadeOutTotal = (int)Math.Max(1, sampleRate / 125); // 8ms anti-pop fade-out on cancel
                int framesPlayed = 0;
                int fadeOutPos = -1;
                float[] scratch = new float[0];
                short[] pcm16Scratch = new short[0];

                while (true)
                {
                    if (session.Cancelled && fadeOutPos >= fadeOutTotal) break;

                    uint actualIdx, flags;
                    long ts;
                    IMFSample sample = null;
                    hr = reader.ReadSample(0xFFFFFFFDu, 0, out actualIdx, out flags, out ts, out sample);
                    if (hr != 0 || (flags & 2) != 0)
                    {
                        if (sample != null) Marshal.ReleaseComObject(sample);
                        break;
                    }
                    if (sample == null) continue;

                    IMFMediaBuffer buf = null;
                    try
                    {
                        if (sample.ConvertToContiguousBuffer(out buf) != 0 || buf == null) continue;
                        IntPtr pSrc;
                        uint maxLen, curLen;
                        if (buf.Lock(out pSrc, out maxLen, out curLen) != 0) continue;
                        try
                        {
                            int totalFloats = (int)(curLen / 4);
                            int totalFrames = totalFloats / channels;
                            if (totalFrames <= 0) continue;

                            if (scratch.Length < totalFloats) scratch = new float[totalFloats];
                            Marshal.Copy(pSrc, scratch, 0, totalFloats);

                            int frameOffset = 0;
                            while (frameOffset < totalFrames)
                            {
                                if (session.Cancelled && fadeOutPos < 0) fadeOutPos = 0;
                                if (fadeOutPos >= fadeOutTotal) break;

                                uint padding = 0;
                                if (client.GetCurrentPadding(out padding) != 0) break;
                                uint avail = bufferFrames > padding ? (bufferFrames - padding) : 0;
                                if (avail == 0)
                                {
                                    Thread.Sleep(4);
                                    continue;
                                }

                                int toWrite = (int)Math.Min(avail, (uint)(totalFrames - frameOffset));
                                if (fadeOutPos >= 0)
                                {
                                    int remFade = fadeOutTotal - fadeOutPos;
                                    if (toWrite > remFade) toWrite = remFade;
                                }
                                if (toWrite <= 0) break;

                                IntPtr pDst;
                                if (render.GetBuffer((uint)toWrite, out pDst) != 0) break;

                                int sampleCount = toWrite * channels;
                                int startIdx = frameOffset * channels;
                                float chunkPeak = 0f;

                                for (int f = 0; f < toWrite; f++)
                                {
                                    float env = gain;
                                    if (framesPlayed < fadeInTotal)
                                        env *= (framesPlayed / (float)fadeInTotal);
                                    if (fadeOutPos >= 0)
                                    {
                                        env *= Math.Max(0f, 1.0f - (fadeOutPos / (float)fadeOutTotal));
                                        fadeOutPos++;
                                    }
                                    framesPlayed++;

                                    int baseI = startIdx + f * channels;
                                    for (int c = 0; c < channels; c++)
                                    {
                                        float v = SoftLimit(scratch[baseI + c] * env);
                                        scratch[baseI + c] = v;
                                        float av = v < 0 ? -v : v;
                                        if (av > chunkPeak) chunkPeak = av;
                                    }
                                }

                                if (isFloat)
                                {
                                    Marshal.Copy(scratch, startIdx, pDst, sampleCount);
                                }
                                else if (bitsPerSample == 16)
                                {
                                    if (pcm16Scratch.Length < sampleCount) pcm16Scratch = new short[sampleCount];
                                    for (int i = 0; i < sampleCount; i++)
                                        pcm16Scratch[i] = (short)(scratch[startIdx + i] * 32767f);
                                    Marshal.Copy(pcm16Scratch, 0, pDst, sampleCount);
                                }

                                render.ReleaseBuffer((uint)toWrite, 0);
                                if (reportPeak && !session.Cancelled) _currentPeak = chunkPeak;
                                frameOffset += toWrite;
                            }
                        }
                        finally
                        {
                            buf.Unlock();
                        }
                    }
                    finally
                    {
                        if (buf != null) Marshal.ReleaseComObject(buf);
                        Marshal.ReleaseComObject(sample);
                    }
                }

                // Drain remaining buffered audio cleanly if finished naturally
                if (!session.Cancelled)
                {
                    for (int w = 0; w < 40 && !session.Cancelled; w++)
                    {
                        uint pad = 0;
                        if (client.GetCurrentPadding(out pad) != 0 || pad == 0) break;
                        Thread.Sleep(6);
                    }
                }

                try { client.Stop(); } catch { }
            }
            catch { }
            finally
            {
                if (pwfx != IntPtr.Zero) CoTaskMemFree(pwfx);
                if (mediaType != null) Marshal.ReleaseComObject(mediaType);
                if (reader != null) Marshal.ReleaseComObject(reader);
                if (render != null) Marshal.ReleaseComObject(render);
                if (client != null) Marshal.ReleaseComObject(client);
                if (dev != null) Marshal.ReleaseComObject(dev);
                if (en != null) Marshal.ReleaseComObject(en);

                int remaining = Interlocked.Decrement(ref session.ActiveStreams);
                if (remaining == 0)
                {
                    bool finishedNaturally = false;
                    lock (_lock)
                    {
                        if (_currentSession == session)
                        {
                            _isPlaying = false;
                            _currentPeak = 0f;
                            finishedNaturally = !session.Cancelled;
                            _currentSession = null;
                        }
                    }
                    if (finishedNaturally && session.OnNaturalComplete != null)
                    {
                        try { session.OnNaturalComplete(); } catch { }
                    }
                }
            }
        }

        public void Dispose()
        {
            StopAll();
            if (_mfStarted)
            {
                try { MFShutdown(); } catch { }
                _mfStarted = false;
            }
        }
    }
}
