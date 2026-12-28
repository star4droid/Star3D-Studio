using System.Runtime.InteropServices; using Star3D.Audio; using System;
namespace Star3D {
/// The C functions of native/audio.cpp.
static unsafe class Snd {
    const string D = "star3dphys";
    [DllImport(D)] internal static extern int a_open(int silent); [DllImport(D)] internal static extern void a_run(int on); [DllImport(D)] internal static extern void a_close(); [DllImport(D)] internal static extern int a_rate(); [DllImport(D)] internal static extern double a_clock(); [DllImport(D)] internal static extern void a_global(float vol, int pause); [DllImport(D)] internal static extern int a_count(); [DllImport(D)] internal static extern void a_render(float* o, int n); [DllImport(D)] internal static extern void a_output(float* o, int n, int ch); [DllImport(D)] internal static extern nint a_backend();
    [DllImport(D)] internal static extern nint a_clip(byte* d, int n, int stream, int mono, int rate); [DllImport(D)] internal static extern nint a_clip_new(int frames, int ch, int rate); [DllImport(D)] internal static extern void a_clip_info(nint c, out int ch, out int rate, out long frames, out long bytes); [DllImport(D)] internal static extern void a_clip_free(nint c); [DllImport(D)] internal static extern int a_clip_get(nint c, float* o, int from, int n); [DllImport(D)] internal static extern int a_clip_peaks(nint c, float* o, int n, int* stop); [DllImport(D)] internal static extern int a_clip_set(nint c, float* s, int from, int n);
    [DllImport(D)] internal static extern int a_voice(); [DllImport(D)] internal static extern void a_voice_free(int i); [DllImport(D)] internal static extern void a_voice_clip(int i, nint c); [DllImport(D)] internal static extern void a_voice_set(int i, float gl, float gr, float mono, float pitch, float low, float send, int bus, int loop); [DllImport(D)] internal static extern void a_voice_play(int i, double pos, double delay); [DllImport(D)] internal static extern void a_voice_state(int i, int cmd); [DllImport(D)] internal static extern int a_voice_get(int i, out double pos); [DllImport(D)] internal static extern void a_voice_seek(int i, double pos); [DllImport(D)] internal static extern void a_voice_output(int i, float* o, int n);
    [DllImport(D)] internal static extern int a_bus(int parent); [DllImport(D)] internal static extern void a_bus_free(int i); [DllImport(D)] internal static extern void a_bus_set(int i, int parent, float vol, int mute, int solo); [DllImport(D)] internal static extern void a_bus_fx(int i, int slot, int kind, int on, float* p); [DllImport(D)] internal static extern void a_bus_fxs(int i, int n); [DllImport(D)] internal static extern void a_bus_level(int i, out float peak, out float rms); [DllImport(D)] internal static extern void a_reverb(int i);
    [DllImport(D)] internal static extern int a_mic(int rate, int frames, int loop); [DllImport(D)] internal static extern void a_mic_stop(); [DllImport(D)] internal static extern int a_mic_read(short* o); [DllImport(D)] internal static extern int a_mic_on();
}
public enum AudioClipLoadType { Auto, DecompressOnLoad, Streaming, CompressedInMemory } public enum AudioDataLoadState { Unloaded, Loading, Loaded, Failed } public enum AudioRolloffMode { Logarithmic, Linear, Custom } public enum AudioVelocityUpdateMode { Auto, Fixed, Dynamic } public enum FFTWindow { Rectangular, Triangle, Hamming, Hanning, Blackman, BlackmanHarris }
[Serializable] public class AudioImport { public AudioClipLoadType loadType; [Tooltip("Half the memory, and the right choice for sounds placed in the world")] public bool forceToMono; [Tooltip("0 keeps the file's own rate"), Min(0)] public int maxSampleRate; }
public unsafe partial class AudioClip : Asset {
    internal nint h; int ch = 1, rate = 44100; long frames, bytes; internal byte[] file; public AudioImport settings = new(); public bool Bad { get; private set; } bool tried;
    public AudioClip() { } internal AudioClip(byte[] f) => file = f; ~AudioClip() { if (h != 0) Snd.a_clip_free(h); }
    internal bool Ready { get { if (h != 0) return true; lock (gate) return Load(); } } bool Load() { if (h != 0) return true; if (tried || file == null) return false; tried = true; bool stream = settings.loadType is AudioClipLoadType.Streaming or AudioClipLoadType.CompressedInMemory || settings.loadType == AudioClipLoadType.Auto && file.Length > (IsWav ? 12_000_000 : 900_000); nint made; fixed (byte* p = file) made = Snd.a_clip(p, file.Length, stream ? 1 : 0, settings.forceToMono ? 1 : 0, settings.maxSampleRate); if (made != 0) { Snd.a_clip_info(made, out ch, out rate, out frames, out bytes); Streams = stream; h = made; } if (h == 0) { Bad = true; Debug.LogWarning($"'{name}' is not a sound the engine can read (wav, mp3, ogg or flac)"); return false; } Look(); Streams = stream; return true; } bool IsWav => file.Length > 12 && file[0] == 'R' && file[1] == 'I'; public bool Streams { get; private set; }
    void Look() => Snd.a_clip_info(h, out ch, out rate, out frames, out bytes); internal void Reload() { if (h != 0) Snd.a_clip_free(h); h = 0; tried = false; Bad = false; }
    public float length => Ready ? frames / (float)rate : 0; public int samples => Ready ? (int)frames : 0; public int channels => Ready ? ch : 0; public int frequency => Ready ? rate : 0; public long memory => Ready ? bytes : 0; public AudioDataLoadState loadState => h != 0 ? AudioDataLoadState.Loaded : Bad ? AudioDataLoadState.Failed : AudioDataLoadState.Unloaded; public bool LoadAudioData() => Ready; public bool UnloadAudioData() { if (file == null || h == 0) return false; Reload(); return true; }
    public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) { var c = new AudioClip { name = name, tried = true }; c.h = Snd.a_clip_new(lengthSamples, channels, frequency); c.Look(); return c; }
    public bool SetData(float[] data, int offsetSamples) { if (!Ready || Streams) return false; fixed (float* p = data) return Snd.a_clip_set(h, p, offsetSamples, Math.Min(data.Length / ch, (int)frames)) > 0; } public bool GetData(float[] data, int offsetSamples) { if (!Ready) return false; fixed (float* p = data) return Snd.a_clip_get(h, p, offsetSamples, data.Length / ch) > 0; }
    readonly object gate = new(); /// The loudest value in each of n equal parts, for drawing the wave. Slow for long sounds, so it is meant for another thread.
    public float[] Peaks(int n, int[] stop = null) { var r = new float[n]; if (!Ready) return r; stop ??= new int[1]; fixed (float* p = r) fixed (int* q = stop) Snd.a_clip_peaks(h, p, n, q); return r; }

    public AudioClipLoadType loadType => settings.loadType;

    public bool preloadAudioData => true;

    public bool loadInBackground => false;

    public bool ambisonic => false;

    public delegate void PCMReaderCallback(float[] data);

    public delegate void PCMSetPositionCallback(int position);
}
public static partial class AudioSettings { public static double dspTime => Snd.a_clock(); public static int outputSampleRate => Snd.a_rate(); public static string backend => Marshal.PtrToStringAnsi(Snd.a_backend()); 
    public static AudioSpeakerMode speakerMode => AudioSpeakerMode.Stereo;

    public static AudioConfiguration GetConfiguration()
    {
        return new AudioConfiguration
        {
            speakerMode = AudioSpeakerMode.Stereo,
            dspBufferSize = 512,
            sampleRate = outputSampleRate,
            numRealVoices = 64,
            numVirtualVoices = 64
        };
    }

    public static void GetDSPBufferSize(out int bufferLength, out int numBuffers)
    {
        bufferLength = 512;
        numBuffers = 2;
    }
}
/// Opens the speaker and moves every sound along once a frame.
public static unsafe class Sound {
    internal static readonly List<AudioSource> sources = new(); internal static readonly List<AudioReverbZone> zones = new(); internal static AudioListener ear; internal static readonly List<AudioListener> ears = new(); static bool open, held; public static bool Silent; static int room = -1; static readonly float[] pr = new float[12]; internal static Vector3 earPos, earVel; internal static Quaternion earRot = Quaternion.identity; static bool earSeen; internal static float zoneSend; public static int playing => Snd.a_count();
    public static bool Open() { if (open) return true; try { open = Snd.a_open(Silent ? 1 : 0) != 0; } catch (DllNotFoundException) { } if (!open) Debug.LogWarning("Sound could not be opened"); return open; }
    /// The app went to the background, or came back.
    public static void Active(bool on) { if (open) Snd.a_run(on ? 1 : 0); } public static void Hold(bool on) { held = on; Global(); } internal static void Global() { if (open) Snd.a_global(AudioListener.vol, held || AudioListener.halted ? 1 : 0); }
    internal static void Begin() { Open(); held = false; AudioListener.halted = false; AudioListener.vol = 1; earSeen = false; Global(); } internal static void Awaken() { foreach (var s in sources.ToArray()) s.Awaken(); } internal static void End() { foreach (var s in sources) s.Quiet(); foreach (var o in shots) Snd.a_voice_free(o.voice); shots.Clear(); foreach (var m in AudioMixer.live.ToArray()) m.Free(); ear = null; if (room >= 0) { Snd.a_bus_free(room); room = -1; } if (open) Snd.a_bus_fxs(0, 0); held = false; Microphone.End(null); }
    internal struct Shot { public int voice; public AudioSource from; public float scale; public AudioClip clip; } internal static readonly List<Shot> shots = new();
    /// Takes a voice; when all are in use, the least important sound gives its own away.
    internal static int Voice(int priority) { int v = Snd.a_voice(); if (v >= 0) return v; AudioSource worst = null; foreach (var s in sources) if (s.voice >= 0 && s.priority > priority && (worst == null || s.priority > worst.priority)) worst = s; if (worst == null) return -1; worst.Drop(); return Snd.a_voice(); }
    internal static void Tick(float dt) { if (!open) return; AudioListener e = null; foreach (var x in ears) if (x.isActiveAndEnabled) { e = x; break; } ear = e; if (e != null) { var p = e.transform.position; earVel = earSeen && dt > 1e-5f ? Vector3.Lerp(earVel, (p - earPos) / dt, .5f) : Vector3.zero; earPos = p; earRot = e.transform.rotation; earSeen = true; e.Filters(); } AudioMixer.TickAll(dt); Zones(); foreach (var s in sources) s.Follow(dt); for (int i = shots.Count - 1; i >= 0; i--) { var o = shots[i]; int st = Snd.a_voice_get(o.voice, out _); if ((st & 1) == 0) { Snd.a_voice_free(o.voice); shots.RemoveAt(i); } else if (o.from != null && !o.from.destroyed) o.from.Feed(o.voice, o.scale, false); } }
    static void Zones() { zoneSend = 0; if (ear == null || zones.Count == 0) { if (room >= 0) Snd.a_reverb(-1); return; } float sum = 0, dec = 0, dmp = 0, wet = 0, del = 0, hf = 0, hr = 0, lf = 0, lr = 0, di = 0, de = 0; foreach (var z in zones) { if (!z.isActiveAndEnabled) continue; float d = Vector3.Distance(z.transform.position, earPos), w = d <= z.minDistance ? 1 : d >= z.maxDistance ? 0 : 1 - (d - z.minDistance) / Mathf.Max(1e-4f, z.maxDistance - z.minDistance); if (w <= 0) continue; sum += w; dec += z.decayTime * w; dmp += z.damping * w; wet += z.level * w; del += z.delay * w; hf += z.roomHF * w; hr += z.HFReference * w; lf += z.roomLF * w; lr += z.LFReference * w; di += z.diffusion * w; de += z.density * w; zoneSend = Mathf.Max(zoneSend, w); } if (sum <= 0) return; if (room < 0) room = Snd.a_bus(0); pr[0] = dec / sum; pr[1] = dmp / sum; pr[2] = 0; pr[3] = wet / sum; pr[4] = del / sum * 1000; pr[5] = hf / sum / 100; pr[6] = hr / sum; pr[7] = lf / sum / 100; pr[8] = lr / sum; pr[9] = di / sum / 100; pr[10] = de / sum / 100; fixed (float* p = pr) Snd.a_bus_fx(room, 0, 4, 1, p); Snd.a_bus_set(room, 0, 1, 0, 0); Snd.a_reverb(room); }
    /// Renders sound without a speaker. For tests and for saving to a file.
    public static float[] Render(int frames) { var o = new float[frames * 2]; fixed (float* p = o) Snd.a_render(p, frames); return o; }
    /// Lets sources play while the editor shows a timeline.
    internal static bool editing; internal static void EditTick(float dt) { editing = true; if (!Open()) return; Global(); Tick(dt); }
    // the editor listens to a clip without playing the game
    static int preview = -1; static AudioClip heardClip; public static AudioClip Previewed => preview >= 0 && (Snd.a_voice_get(preview, out _) & 1) != 0 ? heardClip : null; public static void Preview(AudioClip c, float at = 0, bool loop = false) { StopPreview(); if (c == null || !c.Ready || !Open()) return; preview = Snd.a_voice(); if (preview < 0) return; heardClip = c; Global(); Snd.a_voice_clip(preview, c.h); Snd.a_voice_set(preview, 1, 1, 0, 1, 22000, 0, 0, loop ? 1 : 0); Snd.a_voice_play(preview, at * c.frequency, 0); } public static void StopPreview() { if (preview >= 0) Snd.a_voice_free(preview); preview = -1; heardClip = null; } public static float PreviewTime { get { if (preview < 0 || heardClip == null) return 0; Snd.a_voice_get(preview, out var p); return (float)(p / Math.Max(1, heardClip.frequency)); } }
    internal static void Spectrum(float[] o, float[] s, FFTWindow w) { int n = o.Length, m = n * 2; if ((n & n - 1) != 0) throw new ArgumentException("The array's length must be a power of two"); var im = new float[m]; for (int i = 0; i < m; i++) { float x = i / (float)(m - 1), k = w switch { FFTWindow.Triangle => 1 - MathF.Abs(2 * x - 1), FFTWindow.Hamming => .54f - .46f * MathF.Cos(MathF.Tau * x), FFTWindow.Hanning => .5f - .5f * MathF.Cos(MathF.Tau * x), FFTWindow.Blackman => .42f - .5f * MathF.Cos(MathF.Tau * x) + .08f * MathF.Cos(2 * MathF.Tau * x), FFTWindow.BlackmanHarris => .35875f - .48829f * MathF.Cos(MathF.Tau * x) + .14128f * MathF.Cos(2 * MathF.Tau * x) - .01168f * MathF.Cos(3 * MathF.Tau * x), _ => 1 }; s[i] *= k; } for (int i = 1, j = 0; i < m; i++) { int b = m >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) (s[i], s[j]) = (s[j], s[i]); } for (int len = 2; len <= m; len <<= 1) { float a = -MathF.Tau / len; for (int i = 0; i < m; i += len) for (int k = 0; k < len / 2; k++) { float c = MathF.Cos(a * k), d = MathF.Sin(a * k), xr = s[i + k + len / 2] * c - im[i + k + len / 2] * d, xi = s[i + k + len / 2] * d + im[i + k + len / 2] * c; s[i + k + len / 2] = s[i + k] - xr; im[i + k + len / 2] = im[i + k] - xi; s[i + k] += xr; im[i + k] += xi; } } for (int i = 0; i < n; i++) o[i] = MathF.Sqrt(s[i] * s[i] + im[i] * im[i]) / n; }
}
/// Hears the scene: normally on the main camera.
public sealed unsafe class AudioListener : Behaviour {
    internal static float vol = 1; internal static bool halted; public static float volume { get => vol; set { vol = Mathf.Clamp01(value); Sound.Global(); } } public static bool pause { get => halted; set { halted = value; Sound.Global(); } } public AudioVelocityUpdateMode velocityUpdateMode { get; set; }
    internal override void Enter() { Sound.ears.Add(this); if (Runtime.isPlaying && Sound.ears.Count(e => e.isActiveAndEnabled) > 1) Debug.LogWarning("There is more than one Audio Listener; the first one is used", this); } internal override void Leave() => Sound.ears.Remove(this); internal void Filters() => AudioFilter.Send(gameObject, 0);
    public static void GetOutputData(float[] samples, int channel) { fixed (float* p = samples) Snd.a_output(p, samples.Length, channel); } public static void GetSpectrumData(float[] samples, int channel, FFTWindow window) { var t = new float[samples.Length * 2]; GetOutputData(t, channel); Sound.Spectrum(samples, t, window); }
}
/// Plays a clip from its object's place, or straight to the ears.
public sealed unsafe partial class AudioSource : Behaviour {
    [Show] public AudioClip clip { get => c; set { if (ReferenceEquals(c, value)) return; c = value; if (voice >= 0) Drop(); } } [Show] public AudioMixerGroup outputAudioMixerGroup { get; set; } [Show] public bool mute { get; set; } [Show] public bool bypassEffects { get; set; } [Show] public bool playOnAwake { get; set; } = true; [Show] public bool loop { get; set; } [Show, Range(0, 256), Tooltip("0 is the most important")] public int priority { get; set; } = 128;
    [Show, Range(0, 1)] public float volume { get => vol; set => vol = Mathf.Clamp01(value); } [Show, Range(-3, 3)] public float pitch { get; set; } = 1; [Show, Range(-1, 1), Tooltip("Left or right, for sounds that are not in the world")] public float panStereo { get; set; } [Show, Range(0, 1), Tooltip("0 plays straight to the ears, 1 comes from the object's place")] public float spatialBlend { get; set; } [Show, Range(0, 1.1f)] public float reverbZoneMix { get; set; } = 1;
    [Show, Range(0, 5)] public float dopplerLevel { get; set; } = 1; [Show, Range(0, 360)] public float spread { get; set; } [Show] public AudioRolloffMode rolloffMode { get; set; } [Show, Min(0)] public float minDistance { get; set; } = 1; [Show, Min(.01f)] public float maxDistance { get; set; } = 500; [Show] public AnimationCurve customRolloff { get; set; } = AnimationCurve.EaseInOut(0, 1, 1, 0); public AudioVelocityUpdateMode velocityUpdateMode { get; set; } public bool ignoreListenerVolume { get; set; }
    AudioClip c; float vol = 1; internal int voice = -1; int bus = -1; Vector3 at, vel; bool seen, waiting, halt; float gl, gr, mono, bend = 1, dull = 22000, wet;
    internal override void Enter() { Sound.sources.Add(this); inside = true; seen = woke = false; Awaken(); } bool woke; internal void Awaken() { if (woke || !Runtime.isPlaying) return; woke = true; if (playOnAwake && c != null) Play(); } bool inside; internal override void Leave() { inside = false; Quiet(); Sound.sources.Remove(this); } internal void Quiet() { Drop(); if (bus >= 0) Snd.a_bus_free(bus); bus = -1; woke = false; start = 0; } internal void Drop() { if (voice >= 0) Snd.a_voice_free(voice); voice = -1; halt = waiting = false; }
    int Get(out double p) { p = 0; return voice < 0 ? 0 : Snd.a_voice_get(voice, out p); } public bool isPlaying => (Get(out _) & 3) == 1; public bool isVirtual => false;
    public void Play() => Start_(0); public void Play(ulong delay) => Start_(delay / 44100.0); public void PlayDelayed(float delay) => Start_(Mathf.Max(0, delay)); public void PlayScheduled(double time) => Start_(Math.Max(0, time - AudioSettings.dspTime));
    void Start_(double delay) { if (!Runtime.isPlaying && !Sound.editing || !inside || !isActiveAndEnabled) return; if (c == null || !c.Ready || !Sound.Open()) return; if (halt && voice >= 0) { UnPause(); return; } if (voice < 0) { voice = Sound.Voice(priority); if (voice < 0) return; Snd.a_voice_clip(voice, c.h); } Follow(0); Snd.a_voice_play(voice, start, delay); start = 0; halt = false; } double start;
    public void Stop() { if (voice >= 0) Snd.a_voice_state(voice, 0); halt = false; start = 0; for (int i = Sound.shots.Count - 1; i >= 0; i--) if (ReferenceEquals(Sound.shots[i].from, this)) { Snd.a_voice_free(Sound.shots[i].voice); Sound.shots.RemoveAt(i); } } public void Pause() { if (voice >= 0 && isPlaying) { Snd.a_voice_state(voice, 1); halt = true; } } public void UnPause() { if (voice >= 0 && halt) Snd.a_voice_state(voice, 2); halt = false; }
    public float time { get => c == null || c.frequency == 0 ? 0 : (float)((voice < 0 ? start : Get(out var p) >= 0 ? p : 0) / c.frequency); set { if (c != null && c.Ready) At(value * (double)c.frequency); } } public int timeSamples { get { Get(out var p); return voice < 0 ? (int)start : (int)p; } set => At(value); } void At(double f) { if (voice >= 0 && (Get(out _) & 1) != 0) Snd.a_voice_seek(voice, f); else start = f; }
    public void PlayOneShot(AudioClip k, float volumeScale = 1) { if (!Runtime.isPlaying || k == null || !k.Ready || !Sound.Open() || !isActiveAndEnabled) return; int v = Sound.Voice(priority); if (v < 0) return; Snd.a_voice_clip(v, k.h); Place(0); Feed(v, volumeScale, false); Snd.a_voice_play(v, 0, 0); Sound.shots.Add(new() { voice = v, from = this, scale = volumeScale, clip = k }); }
    public static void PlayClipAtPoint(AudioClip k, Vector3 p, float volume = 1) { if (k == null) return; var g = new GameObject("One shot audio"); g.transform.position = p; var s = g.AddComponent<AudioSource>(); s.clip = k; s.spatialBlend = 1; s.volume = volume; s.Play(); Object.Destroy(g, k.length / Mathf.Max(.1f, 1) + .1f); }
    /// How loud a sound is at a distance, from 0 to 1.
    public float Loudness(float d) { float a = Mathf.Max(minDistance, 1e-4f), b = Mathf.Max(maxDistance, a + 1e-4f); return rolloffMode switch { AudioRolloffMode.Linear => 1 - Mathf.Clamp01((d - a) / (b - a)), AudioRolloffMode.Custom => Mathf.Clamp01(customRolloff?.Evaluate(Mathf.Clamp01(d / b)) ?? 1), _ => a / Mathf.Clamp(d, a, b) }; }
    private void Place(float dt)
{
    Ending();
    float blend = Blend;
    float wide = Wide;
    Vector3 position = transform.position;
    if (dt > 1E-05f)
    {
        vel = (seen ? Vector3.Lerp(vel, (position - at) / dt, 0.5f) : Vector3.zero);
    }
    at = position;
    if (dt > 0f)
    {
        seen = true;
    }
    float num = panStereo;
    float num2 = 1f;
    float a = ((num > 0f) ? (1f - num) : 1f);
    float a2 = ((num < 0f) ? (1f + num) : 1f);
    mono = 0f;
    bend = 1f;
    dull = 22000f;
    wet = Mix * Sound.zoneSend;
    if (blend > 0f && Sound.ear != null)
    {
        Vector3 vector = position - Sound.earPos;
        float magnitude = vector.magnitude;
        num2 = Loudness(magnitude);
        Vector3 vector2 = ((magnitude > 0.0001f) ? (Quaternion.Inverse(Sound.earRot) * (vector / magnitude)) : Vector3.forward);
        float num3 = Mathf.Clamp01(wide / 180f);
        float x = (vector2.x * (1f - num3) * Mathf.Clamp01(magnitude / Mathf.Max(0.05f, minDistance * 0.5f)) + 1f) * (float)Math.PI / 4f;
        float a3 = MathF.Cos(x) * 1.41421f;
        float a4 = MathF.Sin(x) * 1.41421f;
        a3 = Mathf.Min(a3, 1.2f);
        a4 = Mathf.Min(a4, 1.2f);
        if (vector2.z < 0f)
        {
            float num4 = (0f - vector2.z) * (1f - num3);
            dull = Mathf.Lerp(22000f, 9000f, num4 * blend);
            num2 *= 1f - 0.12f * num4;
        }
        a = Mathf.Lerp(a, a3 * num2, blend);
        a2 = Mathf.Lerp(a2, a4 * num2, blend);
        mono = blend * (1f - Mathf.Clamp01(wide / 360f));
        if (dopplerLevel > 0f && magnitude > 0.001f)
        {
            float v = Vector3.Dot(Sound.earVel, vector / magnitude) * dopplerLevel;
            float v2 = Vector3.Dot(vel, vector / magnitude) * dopplerLevel;
            bend = Mathf.Lerp(1f, Mathf.Clamp((343f + Mathf.Clamp(v, -300f, 300f)) / (343f + Mathf.Clamp(v2, -300f, 300f)), 0.25f, 4f), blend);
        }
    }
    gl = a;
    gr = a2;
}
    internal void Feed(int v, float scale, bool lp) { float g = mute ? 0 : vol * scale; int b = Bus(); Snd.a_voice_set(v, gl * g, gr * g, mono, pitch * bend, dull, wet * g, b, lp ? 1 : 0); }
    int Bus() { int to = outputAudioMixerGroup != null ? outputAudioMixerGroup.Bus() : 0; if (bypassEffects || !AudioFilter.Any(gameObject)) { if (bus >= 0) { Snd.a_bus_free(bus); bus = -1; } return to; } if (bus < 0) bus = Snd.a_bus(to); Snd.a_bus_set(bus, to, 1, 0, 0); return bus; }
    internal void Follow(float dt) { if (voice < 0 && !Sound.shots.Exists(s => ReferenceEquals(s.from, this))) { at = transform.position; return; } Place(dt); if (voice >= 0) Feed(voice, 1, loop); if (bus >= 0) AudioFilter.Send(gameObject, bus); }
    public void GetOutputData(float[] samples, int channel) { if (voice < 0) { Array.Clear(samples); return; } fixed (float* p = samples) Snd.a_voice_output(voice, p, Math.Min(4096, samples.Length)); } public void GetSpectrumData(float[] samples, int channel, FFTWindow window) { var t = new float[samples.Length * 2]; GetOutputData(t, channel); Sound.Spectrum(samples, t, window); }

    private AnimationCurve cBlend;

    private AnimationCurve cWet;

    private AnimationCurve cSpread;

    private double end = double.PositiveInfinity;

    [Show]
    public bool bypassListenerEffects { get; set; }

    [Show]
    public bool bypassReverbZones { get; set; }

    public bool ignoreListenerPause { get; set; }

    public bool spatialize { get; set; }

    public bool spatializePostEffects { get; set; }

    [HideInInspector]
    [Show]
    public AnimationCurve blendCurve
    {
        get
        {
            return cBlend;
        }
        set
        {
            cBlend = value;
        }
    }

    [HideInInspector]
    [Show]
    public AnimationCurve reverbCurve
    {
        get
        {
            return cWet;
        }
        set
        {
            cWet = value;
        }
    }

    [HideInInspector]
    [Show]
    public AnimationCurve spreadCurve
    {
        get
        {
            return cSpread;
        }
        set
        {
            cSpread = value;
        }
    }

    private float Far
    {
        get
        {
            if (!(Sound.ear == null))
            {
                return Mathf.Clamp01((transform.position - Sound.earPos).magnitude / Mathf.Max(0.01f, maxDistance));
            }
            return 0f;
        }
    }

    private float Blend
    {
        get
        {
            AnimationCurve animationCurve = cBlend;
            if (animationCurve == null || animationCurve.length <= 0)
            {
                return spatialBlend;
            }
            return Mathf.Clamp01(cBlend.Evaluate(Far));
        }
    }

    private float Wide
    {
        get
        {
            AnimationCurve animationCurve = cSpread;
            if (animationCurve == null || animationCurve.length <= 0)
            {
                return spread;
            }
            return Mathf.Clamp01(cSpread.Evaluate(Far)) * 360f;
        }
    }

    private float Mix
    {
        get
        {
            if (!bypassReverbZones)
            {
                AnimationCurve animationCurve = cWet;
                if (animationCurve == null || animationCurve.length <= 0)
                {
                    return reverbZoneMix;
                }
                return cWet.Evaluate(Far);
            }
            return 0f;
        }
    }

    public void SetCustomCurve(AudioSourceCurveType type, AnimationCurve curve)
    {
        switch (type)
        {
        case AudioSourceCurveType.CustomRolloff:
            customRolloff = curve;
            rolloffMode = AudioRolloffMode.Custom;
            break;
        case AudioSourceCurveType.SpatialBlend:
            cBlend = curve;
            break;
        case AudioSourceCurveType.ReverbZoneMix:
            cWet = curve;
            break;
        default:
            cSpread = curve;
            break;
        }
    }

    public AnimationCurve GetCustomCurve(AudioSourceCurveType type)
    {
        return type switch
        {
            AudioSourceCurveType.CustomRolloff => customRolloff, 
            AudioSourceCurveType.SpatialBlend => cBlend ?? AnimationCurve.Constant(0f, 1f, spatialBlend), 
            AudioSourceCurveType.ReverbZoneMix => cWet ?? AnimationCurve.Constant(0f, 1f, reverbZoneMix), 
            _ => cSpread ?? AnimationCurve.Constant(0f, 1f, spread / 360f), 
        };
    }

    public void SetScheduledEndTime(double time)
    {
        end = time;
    }

    public void SetScheduledStartTime(double time)
    {
        Stop();
        PlayScheduled(time);
    }

    private void Ending()
    {
        if (!(AudioSettings.dspTime < end))
        {
            end = double.PositiveInfinity;
            Stop();
        }
    }
}
/// Effects put on an object with an Audio Source or the Audio Listener, used from top to bottom.
public abstract unsafe class AudioFilter : Behaviour { internal abstract int Kind { get; } internal abstract void Fill(Span<float> p); internal static bool Any(GameObject g) { foreach (var c in g.parts) if (c is AudioFilter { isActiveAndEnabled: true }) return true; return false; } internal static void Send(GameObject g, int bus) { int n = 0; float* p = stackalloc float[12]; foreach (var c in g.parts) if (c is AudioFilter { isActiveAndEnabled: true } f) { new Span<float>(p, 12).Clear(); f.Fill(new Span<float>(p, 12)); Snd.a_bus_fx(bus, n++, f.Kind, 1, p); } Snd.a_bus_fxs(bus, n); } }
[RequireComponent(typeof(Transform))] public sealed class AudioLowPassFilter : AudioFilter { [Show, Range(10, 22000)] public float cutoffFrequency { get; set; } = 5000; [Show, Range(1, 10)] public float lowpassResonanceQ { get; set; } = 1; [Show, Tooltip("On an Audio Source with 3D sound: the cutoff from near to far, where 1 is 22000 Hz. Empty uses the number above")] public AnimationCurve customCutoffCurve { get; set; } = new(); internal override int Kind => 1; float Cut() { if (customCutoffCurve is not { length: > 0 } c || GetComponent<AudioSource>() is not { } s || Object.FindObjectOfType<AudioListener>() is not { } ear) return cutoffFrequency; return Mathf.Clamp(c.Evaluate((ear.transform.position - s.transform.position).magnitude / Mathf.Max(.01f, s.maxDistance)) * 22000, 10, 22000); } internal override void Fill(Span<float> p) { p[0] = Cut(); p[1] = lowpassResonanceQ * .707f; } }
public sealed class AudioHighPassFilter : AudioFilter { [Show, Range(10, 22000)] public float cutoffFrequency { get; set; } = 5000; [Show, Range(1, 10)] public float highpassResonanceQ { get; set; } = 1; internal override int Kind => 2; internal override void Fill(Span<float> p) { p[0] = cutoffFrequency; p[1] = highpassResonanceQ * .707f; } }
public sealed class AudioEchoFilter : AudioFilter { [Show, Range(10, 5000)] public float delay { get; set; } = 500; [Show, Range(0, 1)] public float decayRatio { get; set; } = .5f; [Show, Range(0, 1)] public float wetMix { get; set; } = 1; [Show, Range(0, 1)] public float dryMix { get; set; } = 1; internal override int Kind => 3; internal override void Fill(Span<float> p) { p[0] = delay; p[1] = decayRatio; p[2] = dryMix; p[3] = wetMix; } }
public sealed partial class AudioReverbFilter : AudioFilter { [Show] public AudioReverbPreset reverbPreset { get => pre; set { pre = value; if (value != AudioReverbPreset.User) (room, roomHF, decayTime, decayHFRatio, reflectionsLevel, reflectionsDelay, reverbLevel, reverbDelay) = Rooms.Of(value); } } AudioReverbPreset pre = AudioReverbPreset.Room; [Show, Range(-10000, 0), Tooltip("Loudness of the whole effect, in hundredths of a decibel")] public float room { get; set; } = -1000; [Show, Range(-10000, 0), InspectorName("Room HF"), Tooltip("Loudness of its high part")] public float roomHF { get; set; } = -454; [Show, Range(.1f, 20)] public float decayTime { get; set; } = 0.4f; [Show, Range(.1f, 2), InspectorName("Decay HF Ratio"), Tooltip("Below 1 the high part fades sooner")] public float decayHFRatio { get; set; } = 0.83f; [Show, Range(-10000, 1000), Tooltip("The first echoes")] public float reflectionsLevel { get; set; } = -1646; [Show, Range(0, .3f)] public float reflectionsDelay { get; set; } = 0.002f; [Show, Range(-10000, 2000), Tooltip("The long tail")] public float reverbLevel { get; set; } = 53; [Show, Range(0, .1f)] public float reverbDelay { get; set; } = 0.003f; (float decay, float damp, float delay, float level) M => Rooms.Mix(room, roomHF, decayTime, decayHFRatio, reflectionsLevel, reflectionsDelay, reverbLevel, reverbDelay); public float damping => M.damp; public float delay => M.delay; public float level => M.level; [Show, Range(-10000, 0), InspectorName("Dry Level")] public float dryLevel { get; set; } internal override int Kind => 4; internal override void Fill(Span<float> p) { p[0] = decayTime; p[1] = damping; p[2] = dryLevel <= -9999 ? 0 : MathF.Pow(10, dryLevel / 2000); p[3] = level; p[4] = delay * 1000; p[5] = roomHF / 100; p[6] = hfReference; p[7] = roomLF / 100; p[8] = lfReference; p[9] = diffusion / 100; p[10] = density / 100; } }
public sealed class AudioDistortionFilter : AudioFilter { [Show, Range(0, 1)] public float distortionLevel { get; set; } = .5f; internal override int Kind => 5; internal override void Fill(Span<float> p) => p[0] = distortionLevel; }
public sealed class AudioChorusFilter : AudioFilter { [Show, Range(0, 1)] public float dryMix { get; set; } = .5f; [Show, Range(0, 1), FormerlySerializedAs("wetMix")] public float wetMix1 { get; set; } = .5f; [Show, Range(0, 1)] public float wetMix2 { get; set; } = .5f; [Show, Range(0, 1)] public float wetMix3 { get; set; } = .5f; [Show, Range(.1f, 100)] public float delay { get; set; } = 40; [Show, Range(0, 20)] public float rate { get; set; } = .8f; [Show, Range(0, 1)] public float depth { get; set; } = .03f; internal override int Kind => 6; internal override void Fill(Span<float> p) { p[0] = dryMix; p[1] = (wetMix1 + wetMix2 + wetMix3) / 3; p[2] = delay; p[3] = rate; p[4] = depth; } }
public enum AudioReverbPreset { Off, Generic, PaddedCell, Room, Bathroom, Livingroom, Stoneroom, Auditorium, Concerthall, Cave, Arena, Hangar, CarpetedHallway, Hallway, StoneCorridor, Alley, Forest, City, Mountains, Quarry, Plain, ParkingLot, SewerPipe, Underwater, Drugged, Dizzy, Psychotic, User }
static class Rooms { internal static (float room, float hf, float decay, float ratio, float early, float earlyAt, float late, float lateAt) Of(AudioReverbPreset p) => p switch { AudioReverbPreset.Off => (-10000, -10000, 1, 1, -2602, 0.007f, 200, 0.011f), AudioReverbPreset.Generic => (-1000, -100, 1.49f, 0.83f, -2602, 0.007f, 200, 0.011f), AudioReverbPreset.PaddedCell => (-1000, -6000, 0.17f, 0.1f, -1204, 0.001f, 207, 0.002f), AudioReverbPreset.Room => (-1000, -454, 0.4f, 0.83f, -1646, 0.002f, 53, 0.003f), AudioReverbPreset.Bathroom => (-1000, -1200, 1.49f, 0.54f, -370, 0.007f, 1030, 0.011f), AudioReverbPreset.Livingroom => (-1000, -6000, 0.5f, 0.1f, -1376, 0.003f, -1104, 0.004f), AudioReverbPreset.Stoneroom => (-1000, -300, 2.31f, 0.64f, -711, 0.012f, 83, 0.017f), AudioReverbPreset.Auditorium => (-1000, -476, 4.32f, 0.59f, -789, 0.02f, -289, 0.03f), AudioReverbPreset.Concerthall => (-1000, -500, 3.92f, 0.7f, -1230, 0.02f, -2, 0.029f), AudioReverbPreset.Cave => (-1000, 0, 2.91f, 1.3f, -602, 0.015f, -302, 0.022f), AudioReverbPreset.Arena => (-1000, -698, 7.24f, 0.33f, -1166, 0.02f, 16, 0.03f), AudioReverbPreset.Hangar => (-1000, -1000, 10.05f, 0.23f, -602, 0.02f, 198, 0.03f), AudioReverbPreset.CarpetedHallway => (-1000, -4000, 0.3f, 0.1f, -1831, 0.002f, -1630, 0.03f), AudioReverbPreset.Hallway => (-1000, -300, 1.49f, 0.59f, -1219, 0.007f, 441, 0.011f), AudioReverbPreset.StoneCorridor => (-1000, -237, 2.7f, 0.79f, -1214, 0.013f, 395, 0.02f), AudioReverbPreset.Alley => (-1000, -270, 1.49f, 0.86f, -1204, 0.007f, -4, 0.011f), AudioReverbPreset.Forest => (-1000, -3300, 1.49f, 0.54f, -2560, 0.162f, -613, 0.088f), AudioReverbPreset.City => (-1000, -800, 1.49f, 0.67f, -2273, 0.007f, -2217, 0.011f), AudioReverbPreset.Mountains => (-1000, -2500, 1.49f, 0.21f, -2780, 0.3f, -2014, 0.1f), AudioReverbPreset.Quarry => (-1000, -1000, 1.49f, 0.83f, -10000, 0.061f, 500, 0.025f), AudioReverbPreset.Plain => (-1000, -2000, 1.49f, 0.5f, -2466, 0.179f, -2514, 0.1f), AudioReverbPreset.ParkingLot => (-1000, 0, 1.65f, 1.5f, -1363, 0.008f, -1153, 0.012f), AudioReverbPreset.SewerPipe => (-1000, -1000, 2.81f, 0.14f, 429, 0.014f, 648, 0.021f), AudioReverbPreset.Underwater => (-1000, -4000, 1.49f, 0.1f, -449, 0.007f, 1700, 0.011f), AudioReverbPreset.Drugged => (-1000, 0, 8.39f, 1.39f, -115, 0.002f, 985, 0.03f), AudioReverbPreset.Dizzy => (-1000, -400, 17.23f, 0.56f, -1713, 0.02f, -613, 0.03f), AudioReverbPreset.Psychotic => (-1000, -151, 7.56f, 0.91f, -626, 0.02f, 774, 0.03f), _ => (-1000, -100, 1.49f, .83f, -2602, .007f, 200, .011f) };
    /// From the measures that Unity uses to what the mixer here takes.
    internal static (float decay, float damp, float delay, float level) Mix(float room, float hf_, float decay, float ratio, float early, float earlyAt, float late, float lateAt) => (decay, Mathf.Clamp01(1 - Mathf.Min(1, ratio)) * .8f, Mathf.Min(.3f, earlyAt + lateAt), room <= -9999 ? 0 : Mathf.Min(2, .5f * MathF.Pow(10, (room + 1000) / 2000) * MathF.Pow(10, Mathf.Max(early, late) / 4000))); }
/// Echoes of a place, heard while the listener is inside.
public sealed partial class AudioReverbZone : Behaviour { AudioReverbPreset pre = AudioReverbPreset.Generic; [Show, Min(0)] public float minDistance { get; set; } = 10; [Show, Min(0)] public float maxDistance { get; set; } = 15; [Show] public AudioReverbPreset reverbPreset { get => pre; set { pre = value; if (value != AudioReverbPreset.User) (room, roomHF, decayTime, decayHFRatio, reflections, reflectionsDelay, reverb, reverbDelay) = Rooms.Of(value); } } [Show, Range(-10000, 0), Tooltip("Loudness of the whole effect, in hundredths of a decibel")] public float room { get; set; } = -1000; [Show, Range(-10000, 0), InspectorName("Room HF"), Tooltip("Loudness of its high part")] public float roomHF { get; set; } = -100; [Show, Range(.1f, 20)] public float decayTime { get; set; } = 1.49f; [Show, Range(.1f, 2), InspectorName("Decay HF Ratio"), Tooltip("Below 1 the high part fades sooner")] public float decayHFRatio { get; set; } = 0.83f; [Show, Range(-10000, 1000), Tooltip("The first echoes")] public float reflections { get; set; } = -2602; [Show, Range(0, .3f)] public float reflectionsDelay { get; set; } = 0.007f; [Show, Range(-10000, 2000), Tooltip("The long tail")] public float reverb { get; set; } = 200; [Show, Range(0, .1f)] public float reverbDelay { get; set; } = 0.011f; (float decay, float damp, float delay, float level) M => Rooms.Mix(room, roomHF, decayTime, decayHFRatio, reflections, reflectionsDelay, reverb, reverbDelay); public float damping => M.damp; public float delay => M.delay; public float level => M.level; internal override void Enter() => Sound.zones.Add(this); internal override void Leave() => Sound.zones.Remove(this); }
public static unsafe class Microphone { static AudioClip into; static bool loops; static int len; public static Func<bool> permission = () => true; public static string[] devices => ["Microphone"]; public static AudioClip Start(string deviceName, bool loop, int lengthSec, int frequency) { End(deviceName); if (!permission()) { Debug.LogWarning("The microphone is not allowed yet"); return null; } len = lengthSec * frequency; if (Snd.a_mic(frequency, len, loop ? 1 : 0) == 0) { Debug.LogWarning("The microphone could not be opened"); return null; } loops = loop; return into = AudioClip.Create("Microphone", len, 1, frequency, false); } public static bool IsRecording(string deviceName) => into is not null && Snd.a_mic_on() != 0; public static int GetPosition(string deviceName) => into is null ? 0 : Pull(); static int Pull() { var s = new short[len]; int at; fixed (short* p = s) at = Snd.a_mic_read(p); var f = new float[len]; for (int i = 0; i < len; i++) f[i] = s[i] / 32768f; into.SetData(f, 0); return at; } public static void End(string deviceName) { if (into is null) return; Pull(); Snd.a_mic_stop(); into = null; } }
}
namespace Star3D.Audio {
public enum AudioMixerUpdateMode { Normal, UnscaledTime }
/// What an effect can do: its settings with their limits and units.
public static class MixerEffects { public record struct Param(string name, float min, float max, float def, string unit = ""); public static readonly Dictionary<string, (int kind, Param[] p)> All = new() {
    ["Lowpass"] = (1, [new("Cutoff frequency", 10, 22000, 5000, "Hz"), new("Resonance", .5f, 10, .707f)]), ["Highpass"] = (2, [new("Cutoff frequency", 10, 22000, 500, "Hz"), new("Resonance", .5f, 10, .707f)]), ["Echo"] = (3, [new("Delay", 1, 5000, 500, "ms"), new("Decay", 0, 1, .5f), new("Dry", 0, 1, 1), new("Wet", 0, 1, .5f)]), ["Reverb"] = (4, [new("Decay time", .1f, 20, 1.5f, "s"), new("Damping", 0, 1, .3f), new("Dry", 0, 1, 1), new("Wet", 0, 2, .4f), new("Delay", 0, 300, 10, "ms")]), ["Distortion"] = (5, [new("Level", 0, 1, .5f)]), ["Chorus"] = (6, [new("Dry", 0, 1, .5f), new("Wet", 0, 1, .5f), new("Delay", .1f, 100, 40, "ms"), new("Rate", 0, 20, .8f, "Hz"), new("Depth", 0, 1, .03f), new("Feedback", 0, .95f, 0)]), ["Flange"] = (9, [new("Dry", 0, 1, .45f), new("Wet", 0, 1, .55f), new("Delay", 0, 20, 1, "ms"), new("Rate", 0, 20, .3f, "Hz"), new("Depth", 0, 1, 1), new("Feedback", 0, .95f, .3f)]), ["Compressor"] = (7, [new("Threshold", -60, 0, -12, "dB"), new("Attack", .1f, 500, 10, "ms"), new("Release", 10, 5000, 100, "ms"), new("Make up gain", 0, 30, 0, "dB"), new("Ratio", 1, 50, 4)]), ["Param EQ"] = (8, [new("Center frequency", 20, 22000, 8000, "Hz"), new("Width", .2f, 10, 1), new("Gain", -30, 30, 0, "dB")]), ["Duck Volume"] = (10, [new("Listens to", 0, 9999, 0), new("Threshold", -80, 0, -24, "dB"), new("Ratio", 1, 100, 4), new("Attack", .1f, 5000, 50, "ms"), new("Release", 1, 10000, 400, "ms")]), ["Pitch Shifter"] = (11, [new("Pitch", .5f, 2, 1, "x")]), ["Send"] = (13, [new("Send to", 0, 9999, 0), new("Send level", -80, 20, -80, "dB")]), ["Receive"] = (14, []), ["Normalize"] = (12, [new("Fade in", 10, 20000, 5000, "ms"), new("Lowest volume", 0, 1, .1f), new("Maximum amp", 1, 100, 20, "x")]) }; }
[Serializable] public class MixerEffect { public string type = "Lowpass"; public bool on = true; public List<float> p = new(); public MixerEffect() { } public MixerEffect(string t) { type = t; p = MixerEffects.All[t].p.Select(x => x.def).ToList(); } }
[Serializable] public class MixerStrip { public int id; public string name = "Group"; public int parent = -1; [Range(-80, 20)] public float volume; public bool mute, solo, bypass; public List<MixerEffect> effects = new(); }
[Serializable] public class MixerValue { public int group, effect = -1, param; public float value; } [Serializable] public class MixerShot { public string name = "Snapshot"; public List<MixerValue> values = new(); } [Serializable] public class MixerExposed { public string name = "Parameter"; public int group, effect = -1, param; }
/// A strip of a mixer that sources play into.
public sealed class AudioMixerGroup : Asset { public AudioMixer audioMixer { get; internal set; } internal int id; internal int Bus() => audioMixer.BusOf(id); /// How loud it is right now: the highest point and the average.
    public (float peak, float rms) Level { get { if (!audioMixer.Has(id)) return default; Snd.a_bus_level(audioMixer.BusOf(id), out var a, out var b); return (a, b); } } }
public sealed class AudioMixerSnapshot : Asset { public AudioMixer audioMixer { get; internal set; } internal MixerShot shot; public void TransitionTo(float timeToReach) => audioMixer.TransitionToSnapshots([this], [1], timeToReach); }
public sealed unsafe class AudioMixer : Asset {
    public List<MixerStrip> strips = new() { new() { id = 0, name = "Master" } }; public List<MixerShot> snapshots = new() { new() { name = "Snapshot" } }; public List<MixerExposed> exposed = new(); public int startSnapshot; public AudioMixerGroup outputAudioMixerGroup; public AudioMixerUpdateMode updateMode;
    internal static readonly HashSet<AudioMixer> live = new(); readonly Dictionary<int, int> bus = new(); readonly Dictionary<int, AudioMixerGroup> made = new(); readonly Dictionary<string, float> forced = new(); Dictionary<(int, int, int), float> now, from, to; float t, span;
    public MixerStrip Strip(int id) => strips.FirstOrDefault(s => s.id == id); public int NextId() => strips.Count == 0 ? 0 : strips.Max(s => s.id) + 1; internal bool Has(int id) => bus.ContainsKey(id); public AudioMixerGroup Group(int id) { if (made.TryGetValue(id, out var g)) { g.name = Strip(id)?.name ?? g.name; return g; } var s = Strip(id); return s == null ? null : made[id] = new AudioMixerGroup { audioMixer = this, id = id, name = s.name, guid = guid + "#" + id }; } internal Asset Part(string p) => int.TryParse(p, out var i) ? Group(i) : p.StartsWith("Snapshot/") && FindSnapshot(p[9..]) is { } sh ? shots.TryGetValue(p, out var had) ? had : shots[p] = Named(sh, guid + "#" + p) : null; readonly Dictionary<string, AudioMixerSnapshot> shots = new(); static AudioMixerSnapshot Named(AudioMixerSnapshot s, string g) { s.guid = g; return s; }
    public string PathOf(int id) { var l = new List<string>(); for (var s = Strip(id); s != null && l.Count < 64; s = Strip(s.parent)) l.Insert(0, s.name); return string.Join("/", l); } public AudioMixerGroup[] FindMatchingGroups(string subPath) => strips.Where(s => PathOf(s.id).Contains(subPath ?? "", StringComparison.OrdinalIgnoreCase)).Select(s => Group(s.id)).ToArray(); public AudioMixerSnapshot FindSnapshot(string n) { var s = snapshots.FirstOrDefault(x => x.name == n); return s == null ? null : new AudioMixerSnapshot { audioMixer = this, shot = s, name = n }; }
    internal int BusOf(int id) { if (bus.TryGetValue(id, out int b)) return b; var s = Strip(id); if (s == null) return bus.Count == 0 && strips.Count == 0 ? 0 : id == strips[0].id ? 0 : BusOf(strips[0].id); live.Add(this); bus[id] = b = Snd.a_bus(Up(s)); foreach (var o in strips) if (!bus.ContainsKey(o.id)) BusOf(o.id); Push(s, b); return b; } int Up(MixerStrip s) => Strip(s.parent) != null && s.parent != s.id ? BusOf(s.parent) : outputAudioMixerGroup != null && !ReferenceEquals(outputAudioMixerGroup.audioMixer, this) ? outputAudioMixerGroup.Bus() : 0; internal void Free() { foreach (var b in bus.Values) Snd.a_bus_free(b); bus.Clear(); live.Remove(this); forced.Clear(); now = from = to = null; }
    /// The saved value of a setting; effect -1 is the volume.
    public float Saved(int g, int e, int p) { var s = Strip(g); return s == null ? 0 : e < 0 ? s.volume : e < s.effects.Count && p < s.effects[e].p.Count ? s.effects[e].p[p] : 0; } Dictionary<(int, int, int), float> Of(MixerShot k) { var d = new Dictionary<(int, int, int), float>(); foreach (var v in k.values) d[(v.group, v.effect, v.param)] = v.value; return d; }
    float Value(int g, int e, int p) { foreach (var x in exposed) if (x.group == g && x.effect == e && x.param == p && forced.TryGetValue(x.name, out var f)) return f; now ??= startSnapshot >= 0 && startSnapshot < snapshots.Count ? Of(snapshots[startSnapshot]) : new(); return now.TryGetValue((g, e, p), out var v) ? v : Saved(g, e, p); }
    void Push(MixerStrip s, int b) { float db = Value(s.id, -1, 0); Snd.a_bus_set(b, Up(s), db <= -79.9f ? 0 : MathF.Pow(10, db / 20), s.mute ? 1 : 0, s.solo ? 1 : 0); float* q = stackalloc float[12]; for (int i = 0; i < s.effects.Count; i++) { var e = s.effects[i]; if (!MixerEffects.All.TryGetValue(e.type, out var m)) continue; for (int k = 0; k < 12; k++) q[k] = k < m.p.Length ? Mathf.Clamp(Value(s.id, i, k), m.p[k].min, m.p[k].max) : 0; if (m.kind is 10 or 13) q[0] = Has((int)q[0]) ? bus[(int)q[0]] : -1; Snd.a_bus_fx(b, i, m.kind, e.on && !s.bypass ? 1 : 0, q); } Snd.a_bus_fxs(b, s.effects.Count); }
    internal static void TickAll(float dt) { foreach (var m in live) m.Tick(m.updateMode == AudioMixerUpdateMode.UnscaledTime ? Time.unscaledDeltaTime : dt); } void Tick(float dt) { if (to != null) { t += dt; float k = span <= 0 ? 1 : Mathf.Clamp01(t / span); var d = new Dictionary<(int, int, int), float>(); foreach (var q in from.Keys.Union(to.Keys)) { float a = from.TryGetValue(q, out var x) ? x : Saved(q.Item1, q.Item2, q.Item3), b = to.TryGetValue(q, out var y) ? y : Saved(q.Item1, q.Item2, q.Item3); d[q] = a + (b - a) * k; } now = d; if (k >= 1) { now = to; to = from = null; } } foreach (var o in strips) if (!bus.ContainsKey(o.id)) BusOf(o.id); foreach (var id in bus.Keys.ToArray()) if (Strip(id) == null) { Snd.a_bus_free(bus[id]); bus.Remove(id); } foreach (var (id, b) in bus) if (Strip(id) is { } s) Push(s, b); }
    public bool SetFloat(string n, float value) { if (!exposed.Any(e => e.name == n)) { Debug.LogWarning($"The mixer '{name}' has no exposed setting named '{n}'"); return false; } forced[n] = value; return true; } public bool ClearFloat(string name) => forced.Remove(name); public bool GetFloat(string n, out float value) { var e = exposed.FirstOrDefault(x => x.name == n); value = e == null ? 0 : Value(e.group, e.effect, e.param); return e != null; }
    public void TransitionToSnapshots(AudioMixerSnapshot[] snapshots, float[] weights, float timeToReach) { now ??= new(); from = new(now); var d = new Dictionary<(int, int, int), float>(); float sum = Mathf.Max(1e-6f, weights.Sum()); var each = snapshots.Select(x => Of(x.shot)).ToArray(); foreach (var k in each.SelectMany(x => x.Keys).Distinct()) { float v = 0; for (int i = 0; i < each.Length; i++) v += (each[i].TryGetValue(k, out var y) ? y : Saved(k.Item1, k.Item2, k.Item3)) * weights[i] / sum; d[k] = v; } to = d; t = 0; span = timeToReach; if (timeToReach <= 0) Tick(0); }
}
}
