using System.Reflection; using System; using System.Collections.Generic; using System.Linq;
namespace Star3D;
public enum TrackKind { Position, Rotation, Scale, Float }
/// One animated value of one object: straight, stepped or curved between its keys.
[Serializable] public sealed class Track {
    public string path = "", type = "", property = ""; public TrackKind kind; public float[] times = [], values = [], tangents; public bool step; /// For values that are assets, such as a sprite: the keys count into this list.
    public List<Object> refs; public int Size => kind switch { TrackKind.Rotation => 4, TrackKind.Float => 1, _ => 3 };
    int Find(float t, ref int hint) { int n = times.Length; if (hint < n - 1 && hint >= 0 && times[hint] <= t) { if (t < times[hint + 1]) return hint; if (hint + 2 < n && t < times[hint + 2]) return ++hint; } int lo = 0, hi = n - 1; while (hi - lo > 1) { int m = (lo + hi) / 2; if (times[m] <= t) lo = m; else hi = m; } return hint = lo; }
    public void Sample(float t, ref int hint, Span<float> o) { int n = times.Length, w = Size; if (n == 0) return; if (n == 1 || t <= times[0]) { values.AsSpan(0, w).CopyTo(o); return; } if (t >= times[n - 1]) { values.AsSpan((n - 1) * w, w).CopyTo(o); return; } int i = Find(t, ref hint); float a = times[i], d = times[i + 1] - a, u = d > 0 ? (t - a) / d : 1; var p = values.AsSpan(i * w, w); var q = values.AsSpan((i + 1) * w, w); if (step) { p.CopyTo(o); return; } if (tangents is { Length: > 0 }) { float u2 = u * u, u3 = u2 * u, h0 = 2 * u3 - 3 * u2 + 1, h1 = u3 - 2 * u2 + u, h2 = -2 * u3 + 3 * u2, h3 = u3 - u2; for (int c = 0; c < w; c++) { float ot = tangents[(i * 2 + 1) * w + c], it = tangents[(i + 1) * 2 * w + c]; o[c] = float.IsInfinity(ot) || float.IsInfinity(it) ? p[c] : h0 * p[c] + h1 * d * ot + h2 * q[c] + h3 * d * it; } } else if (kind == TrackKind.Rotation) { float dot = p[0] * q[0] + p[1] * q[1] + p[2] * q[2] + p[3] * q[3], s = dot < 0 ? -1 : 1; if (dot * s > .9995f) for (int c = 0; c < 4; c++) o[c] = p[c] + (q[c] * s - p[c]) * u; else { float th = MathF.Acos(Mathf.Min(1, dot * s)), si = MathF.Sin(th), x = MathF.Sin((1 - u) * th) / si, y = MathF.Sin(u * th) / si * s; for (int c = 0; c < 4; c++) o[c] = p[c] * x + q[c] * y; } } else for (int c = 0; c < w; c++) o[c] = p[c] + (q[c] - p[c]) * u; if (kind == TrackKind.Rotation) { float l = MathF.Sqrt(o[0] * o[0] + o[1] * o[1] + o[2] * o[2] + o[3] * o[3]); if (l > 1e-9f) for (int c = 0; c < 4; c++) o[c] /= l; } }
    public Track Cut(float a, float b) { var r = new Track { path = path, type = type, property = property, kind = kind, step = step }; int w = Size; if (times.Length == 0) return r; if (a <= 0 && times[^1] <= b + 1e-4f) { r.times = times; r.values = values; r.tangents = tangents; return r; } var t = new List<float>(); var v = new List<float>(); Span<float> o = stackalloc float[4]; int h = 0; void Key(float at, Span<float> z) { Sample(at, ref h, z); t.Add(at - a); for (int c = 0; c < w; c++) v.Add(z[c]); } var src = tangents is { Length: > 0 } ? Enumerable.Range(0, (int)MathF.Ceiling((b - a) * 60) + 1).Select(i => a + i / 60f) : times; Key(a, o); foreach (var x in src) if (x > a + 1e-4f && x < b - 1e-4f) Key(x, o); if (b > a) Key(b, o); r.times = t.ToArray(); r.values = v.ToArray(); return r; }

    internal bool Still()
    {
        int size = Size;
        for (int i = size; i < values.Length; i++)
        {
            if (MathF.Abs(values[i] - values[i % size]) > 1E-05f)
            {
                return false;
            }
        }
        return true;
    }

    internal void Reduce(float err)
    {
        int num = times.Length;
        int w = Size;
        if (num < 3 || err <= 0f)
        {
            return;
        }
        float[] array = tangents;
        if ((array != null && array.Length > 0) || step || refs != null)
        {
            return;
        }
        float num2 = 0.0001f;
        if (kind != TrackKind.Rotation)
        {
            for (int i = 0; i < w; i++)
            {
                float num3 = float.MaxValue;
                float num4 = float.MinValue;
                for (int j = 0; j < num; j++)
                {
                    num3 = MathF.Min(num3, values[j * w + i]);
                    num4 = MathF.Max(num4, values[j * w + i]);
                }
                num2 = MathF.Max(num2, num4 - num3);
            }
        }
        float lim = ((kind == TrackKind.Rotation) ? MathF.Cos(err * 0.5f * ((float)Math.PI / 180f)) : (num2 * err * 0.01f));
        List<int> list = new List<int> { 0 };
        int num5 = 0;
        while (num5 < num - 1)
        {
            int num6 = 1;
            int num7 = num5 + 1;
            while (num5 + num6 < num && num6 <= 64 && Fits(num5, num5 + num6))
            {
                num7 = num5 + num6;
                num6 *= 2;
            }
            for (int num8 = Math.Min(num - 1, num5 + num6); num8 > num7; num8--)
            {
                if (Fits(num5, num8))
                {
                    num7 = num8;
                    break;
                }
            }
            list.Add(num5 = num7);
        }
        if (list.Count != num)
        {
            times = list.Select((int num9) => times[num9]).ToArray();
            values = list.SelectMany((int num9) => values.Skip(num9 * w).Take(w)).ToArray();
        }
        bool Fits(int x, int y)
        {
            for (int k = x + 1; k < y; k++)
            {
                float t = (times[k] - times[x]) / (times[y] - times[x]);
                if (kind == TrackKind.Rotation)
                {
                    Quaternion quaternion = Quaternion.Slerp(Q(x), Q(y), t);
                    Quaternion quaternion2 = Q(k);
                    if (MathF.Abs(quaternion.x * quaternion2.x + quaternion.y * quaternion2.y + quaternion.z * quaternion2.z + quaternion.w * quaternion2.w) < lim)
                    {
                        return false;
                    }
                }
                else
                {
                    for (int l = 0; l < w; l++)
                    {
                        if (MathF.Abs(Mathf.Lerp(values[x * w + l], values[y * w + l], t) - values[k * w + l]) > lim)
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }
        Quaternion Q(int k)
        {
            return new Quaternion(values[k * 4], values[k * 4 + 1], values[k * 4 + 2], values[k * 4 + 3]);
        }
    }
}
[Serializable] public class AnimationEvent { public string functionName = "", stringParameter = ""; public float time, floatParameter; public int intParameter; public Object objectReferenceParameter; public SendMessageOptions messageOptions; internal AnimationEvent Copy() => (AnimationEvent)MemberwiseClone(); [NonSerialized] internal AnimatorStateInfo state; public AnimationState animationState { get; internal set; } public AnimatorStateInfo animatorStateInfo { get => state; internal set => state = value; } public AnimatorClipInfo animatorClipInfo { get; internal set; } public bool isFiredByLegacy => animationState != null; public bool isFiredByAnimator { get; internal set; } }
/// Movement over time for any set of objects and values.
/// Something an animator can play: a clip or a blend tree.
public abstract class Motion : Asset { public virtual float averageDuration => 0; public virtual Vector3 averageSpeed => default; public virtual bool isLooping => false; public virtual float averageAngularSpeed => 0; public virtual float apparentSpeed => 0; public virtual bool isHumanMotion => false; public virtual bool legacy { get; set; } }
public sealed partial class AnimationClip : Motion {
    public List<Track> tracks = new(); public float length; [Show] public float frameRate { get; set; } = 60; public bool loopTime, loopPose, mirror, lockRotation, lockY, lockXZ; public float cycleOffset; public AnimationEvent[] events = []; /// Holds body motion that any humanoid can play: tracks are named by human bone.
    public bool human; public bool isLooping => loopTime; public bool isHumanMotion => human; public WrapMode wrapMode { get => loopTime ? WrapMode.Loop : WrapMode.Once; set => loopTime = value is WrapMode.Loop or WrapMode.PingPong; } public bool empty => tracks.Count == 0 && Muscles == null; public Vector3 averageSpeed { get { if (Muscles is { } mu) return lockXZ && lockY || length <= 0 ? default : mu.Way(length, !lockXZ, !lockY); var t = tracks.Find(x => x.path == "#Root" && x.kind == TrackKind.Position); if (t == null || t.times.Length < 2 || length <= 0) return default; int n = t.values.Length; return new Vector3(t.values[n - 3] - t.values[0], t.values[n - 2] - t.values[1], t.values[n - 1] - t.values[2]) / length; } }
    /// Body movement written in muscles, as clips of Unity hold it.
    public MuscleCurves muscles; MuscleCurves loose; int looseOf; System.Runtime.CompilerServices.ConditionalWeakTable<Avatar, AnimationClip> bodies; internal BodyMotion body;
    internal MuscleCurves Muscles { get { if (muscles is { count: > 0 }) return muscles; if (curves.Count == 0) return null; int k = HashCode.Combine(curves.Count, length, curves[^1].curve?.length); if (looseOf == k) return loose; looseOf = k; var l = curves.Where(c => c.curve != null && MuscleCurves.Is(c.name)).Select(c => (c.name, c.curve)).ToList(); bodies = null; return loose = l.Count == 0 ? null : MuscleCurves.Of(l, Mathf.Clamp(frameRate, 30, 60), length); } }
    /// This clip for one body: muscles become movement of its bones. Another clip stays as it is.
    internal AnimationClip For(Avatar av) { if (av is not { isHuman: true, Axes: not null } || Muscles is not { } m) return this; bodies ??= new(); if (bodies.TryGetValue(av, out var c)) return c; c = new AnimationClip { name = name, frameRate = frameRate, length = length, loopTime = loopTime, loopPose = loopPose, mirror = mirror, lockRotation = lockRotation, lockY = lockY, lockXZ = lockXZ, cycleOffset = cycleOffset, events = events, human = true, curves = curves.Where(k => !MuscleCurves.Is(k.name)).ToList(), additiveTime = additiveTime }; c.body = m.For(av, length); c.tracks = [.. c.body.tracks, .. tracks]; bodies.AddOrUpdate(av, c); return c; }
    public void AddEvent(AnimationEvent evt) => events = events.Append(evt).OrderBy(x => x.time).ToArray(); public void ClearCurves() { tracks.Clear(); curves.Clear(); muscles = null; length = 0; }
    public void SetCurve(string relativePath, Type type, string propertyName, AnimationCurve curve) { if (type == typeof(Animator) && MuscleCurves.Is(propertyName)) { curves.RemoveAll(c => c.name == propertyName); if (curve is { length: > 0 }) { curves.Add(new() { name = propertyName, curve = curve }); human = true; length = Mathf.Max(length, curve.keys[^1].time); } return; } tracks.RemoveAll(t => t.path == relativePath && t.type == type.Name && t.property == propertyName); if (curve == null || curve.length == 0) return; tracks.Add(new() { path = relativePath, type = type.Name, property = propertyName, kind = TrackKind.Float, times = curve.keys.Select(k => k.time).ToArray(), values = curve.keys.Select(k => k.value).ToArray(), tangents = curve.keys.SelectMany(k => new[] { k.inTangent, k.outTangent }).ToArray() }); length = Mathf.Max(length, curve.keys[^1].time); }
    public AnimationClip Cut(float a, float b) => new() { name = name, frameRate = frameRate, length = Mathf.Max(0, b - a), tracks = tracks.Select(t => t.Cut(a, b)).ToList(), human = human, muscles = Muscles?.Cut(a, b) };
    /// Poses an object the way it is at one moment of this clip.
    public void SampleAnimation(GameObject go, float time) { var av = human ? go.GetComponent<Animator>()?.avatar : null; var p = sampled is { } o && o.root == go.transform && o.avatar == av && !o.Lost && o.t.Length == go.transform.hierarchyCount ? o : sampled = new BonePose(go.transform, av); p.Read(); if (p.body != null) { p.bodyOn = false; } p.Apply(this, time, 1, null, false, false); p.Body(); p.Write(); } static BonePose sampled;
    /// Poses an object for display, giving body motion to its humanoid skeleton.
    /// The place and turn the clip gives the object itself. Zero when it leaves it alone.
    internal (Vector3 p, Quaternion q) RootAt(float t) { Vector3 a = default, e = default; var q = Quaternion.identity; bool euler = false; Span<float> o = stackalloc float[4]; foreach (var k in Round.tracks) { if (k.path != "" || k.times.Length == 0) continue; int h = 0; k.Sample(t, ref h, o); if (k.kind == TrackKind.Position) a = new(o[0], o[1], o[2]); else if (k.kind == TrackKind.Rotation) q = new(o[0], o[1], o[2], o[3]); else if (k.kind == TrackKind.Float && k.type == "Transform") { int i = k.property[^1] - 'x'; if (i is < 0 or > 2) continue; if (k.property.Contains("osition")) a[i] = o[0]; else if (k.property.Contains("uler")) { e[i] = o[0]; euler = true; } } } return (a, euler ? Quaternion.Euler(e) : q); }
    public void SampleOn(GameObject g, float t) { var av = g.GetComponent<Animator>()?.avatar; var p = shown is { } s && s.root == g.transform && s.avatar == av && !s.Lost ? s : shown = new BonePose(g.transform, av); p.Rest(); p.Apply(this, t, 1, null, false, false); p.Body(); p.Write(); } static BonePose shown;
    /// Rewrites bone movement as body movement relative to the T-pose, so another character can play it.
    public AnimationClip ToHuman(Avatar av, GameObject root)
{
    AnimationClip animationClip = new AnimationClip
    {
        name = name,
        frameRate = frameRate,
        length = length,
        loopTime = loopTime,
        loopPose = loopPose,
        mirror = mirror,
        cycleOffset = cycleOffset,
        lockRotation = lockRotation,
        lockY = lockY,
        lockXZ = lockXZ,
        events = events,
        human = true,
        curves = curves,
        additiveTime = additiveTime
    };
    HashSet<string> hashSet = new HashSet<string>(av.human.Values);
    /* the object itself and what stands above the hips belong to the walk of the whole body, never to another model */
    string hipsAt = av.human.GetValueOrDefault("Hips") ?? "";
    foreach (Track track2 in tracks)
    {
        if (track2.kind != TrackKind.Float && (track2.path == "" || hipsAt.StartsWith(track2.path + "/"))) continue;
        if (track2.kind == TrackKind.Float || (!hashSet.Contains(track2.path) && !av.Between(track2.path)))
        {
            animationClip.tracks.Add(track2);
        }
    }
    int n = Math.Max(2, (int)MathF.Ceiling(length * Mathf.Min(60f, Mathf.Max(frameRate, 30f))) + 1);
    float[] array = (from i in Enumerable.Range(0, n)
        select length * (float)i / (float)(n - 1)).ToArray();
    HumanRig humanRig = av.Rig();
    float[][] array2 = humanRig.bones.Select((string _) => new float[n * 4]).ToArray();
    float[] array3 = new float[n * 3];
    int[] array4 = new int[tracks.Count];
    Dictionary<string, (Track, int)[]> dictionary = (from x in tracks.Select((Track t, int i) => (t: t, i: i))
        where x.t.kind != TrackKind.Float
        group x by x.t.path).ToDictionary((IGrouping<string, (Track t, int i)> g) => g.Key, (IGrouping<string, (Track t, int i)> g) => g.ToArray());
    Span<float> o = stackalloc float[4];
    for (int num = 0; num < n; num++)
    {
        humanRig.Reset();
        foreach (KeyValuePair<string, (Track, int)[]> item in dictionary)
        {
            item.Deconstruct(out var key, out var value);
            string key2 = key;
            (Track, int)[] array5 = value;
            if (!humanRig.index.TryGetValue(key2, out var value2))
            {
                continue;
            }
            value = array5;
            for (int num2 = 0; num2 < value.Length; num2++)
            {
                var (track, num3) = value[num2];
                track.Sample(array[num], ref array4[num3], o);
                if (track.kind == TrackKind.Rotation)
                {
                    humanRig.lr[value2] = new Quaternion(o[0], o[1], o[2], o[3]);
                }
                else if (track.kind == TrackKind.Position)
                {
                    humanRig.lp[value2] = new Vector3(o[0], o[1], o[2]);
                }
            }
        }
        humanRig.Solve();
        humanRig.Normalise();
        for (int num4 = 0; num4 < array2.Length; num4++)
        {
            Quaternion quaternion = humanRig.norm[num4];
            if (num > 0 && quaternion.x * array2[num4][num * 4 - 4] + quaternion.y * array2[num4][num * 4 - 3] + quaternion.z * array2[num4][num * 4 - 2] + quaternion.w * array2[num4][num * 4 - 1] < 0f)
            {
                quaternion = new Quaternion(0f - quaternion.x, 0f - quaternion.y, 0f - quaternion.z, 0f - quaternion.w);
            }
            array2[num4][num * 4] = quaternion.x;
            array2[num4][num * 4 + 1] = quaternion.y;
            array2[num4][num * 4 + 2] = quaternion.z;
            array2[num4][num * 4 + 3] = quaternion.w;
        }
        Vector3 hips = humanRig.hips;
        array3[num * 3] = hips.x;
        array3[num * 3 + 1] = hips.y;
        array3[num * 3 + 2] = hips.z;
    }
    for (int num5 = 0; num5 < array2.Length; num5++)
    {
        animationClip.tracks.Add(new Track
        {
            path = "#" + humanRig.bones[num5],
            kind = TrackKind.Rotation,
            times = array,
            values = array2[num5]
        });
    }
    animationClip.tracks.Add(new Track
    {
        path = "#Hips",
        kind = TrackKind.Position,
        times = array,
        values = array3
    });
    return animationClip;
}

    public List<ClipCurve> curves = new List<ClipCurve>();

    public float additiveTime;

    private AnimationClip round;

    private int roundOf;

    internal AnimationClip Round
    {
        get
        {
            if (!loopPose || !loopTime || length <= 0f)
            {
                return this;
            }
            int num = HashCode.Combine(tracks.Count, length, (tracks.Count > 0) ? tracks[0].times.Length : 0);
            if (round != null && roundOf == num)
            {
                return round;
            }
            roundOf = num;
            body?.All();
            round = new AnimationClip
            {
                name = name,
                frameRate = frameRate,
                length = length,
                loopTime = true,
                mirror = mirror,
                lockRotation = lockRotation,
                lockY = lockY,
                lockXZ = lockXZ,
                cycleOffset = cycleOffset,
                events = events,
                human = human,
                curves = curves,
                additiveTime = additiveTime,
                tracks = tracks.Select((Track t) => Bend(t)).ToList()
            };
            return round;
        }
    }

    public bool humanMotion => human;

    public bool legacy { get; set; }

    public bool hasRootCurves => tracks.Any((Track t) => t.path == "");

    public bool hasGenericRootTransform
    {
        get
        {
            if (!human)
            {
                return hasRootCurves;
            }
            return false;
        }
    }

    public Bounds localBounds { get; set; }

    private Track Bend(Track t)
    {
        int num = t.times.Length;
        int size = t.Size;
        if (num >= 2 && !t.step && t.refs is not { Count: > 0 })
        {
            float[] tangents = t.tangents;
            if (tangents == null || tangents.Length <= 0)
            {
                Track track = new Track
                {
                    path = t.path,
                    type = t.type,
                    property = t.property,
                    kind = t.kind,
                    times = t.times,
                    values = (float[])t.values.Clone()
                };
                bool flag = t.path == "#Hips";
                if (t.kind == TrackKind.Rotation)
                {
                    Quaternion b = Q(0) * Quaternion.Inverse(Q(num - 1));
                    if (flag && !lockRotation)
                    {
                        b *= Quaternion.Euler(0f, 0f - Mathf.DeltaAngle(0f, b.eulerAngles.y), 0f);
                    }
                    for (int i = 1; i < num; i++)
                    {
                        Quaternion quaternion = Quaternion.Slerp(Quaternion.identity, b, t.times[i] / length) * Q(i);
                        ref float reference = ref track.values[i * 4];
                        ref float reference2 = ref track.values[i * 4 + 1];
                        ref float reference3 = ref track.values[i * 4 + 2];
                        ref float reference4 = ref track.values[i * 4 + 3];
                        float x = quaternion.x;
                        float y = quaternion.y;
                        float z = quaternion.z;
                        float w = quaternion.w;
                        reference = x;
                        reference2 = y;
                        reference3 = z;
                        reference4 = w;
                    }
                }
                else
                {
                    for (int j = 0; j < size; j++)
                    {
                        if (!flag || j == 1 || lockXZ)
                        {
                            float num2 = t.values[j] - t.values[(num - 1) * size + j];
                            for (int k = 1; k < num; k++)
                            {
                                track.values[k * size + j] += num2 * t.times[k] / length;
                            }
                        }
                    }
                }
                return track;
            }
        }
        return t;
        Quaternion Q(int num3)
        {
            return new Quaternion(t.values[num3 * 4], t.values[num3 * 4 + 1], t.values[num3 * 4 + 2], t.values[num3 * 4 + 3]);
        }
    }

    internal void Settle(ClipSettings s, Avatar av, GameObject root)
    {
        curves = s.curves;
        additiveTime = (s.additiveReferencePose ? s.additivePoseTime : 0f);
        AvatarMask mk = s.Mask();
        if ((object)mk != null && mk != null)
        {
            tracks.RemoveAll((Track t) => (!t.path.StartsWith('#')) ? (mk.paths.Count > 0 && !mk.paths.Contains(t.path)) : (!mk.Allows(t.path.Substring(1))));
        }
        if (s.maskFrom == MaskSource.CreateFromThisModel && s.masked.Count > 0)
        {
            tracks.RemoveAll((Track t) => s.masked.Contains(t.path));
        }
        string hip = (human ? "#Hips" : av?.root);
        if (string.IsNullOrEmpty(hip))
        {
            return;
        }
        Track track = tracks.Find((Track t) => t.path == hip && t.kind == TrackKind.Rotation);
        Track track2 = tracks.Find((Track t) => t.path == hip && t.kind == TrackKind.Position);
        float num = s.rotationOffset;
        float[] times;
        if (s.rotationBasis == RootBasis.BodyOrientation && track != null)
        {
            times = track.times;
            if (times != null && times.Length > 0)
            {
                Vector3 vector = new Quaternion(track.values[0], track.values[1], track.values[2], track.values[3]) * Vector3.forward;
                vector.y = 0f;
                if (vector.sqrMagnitude > 1E-06f)
                {
                    num -= MathF.Atan2(vector.x, vector.z) * (180f / (float)Math.PI);
                }
            }
        }
        if (MathF.Abs(num) > 0.001f)
        {
            Quaternion quaternion = Quaternion.Euler(0f, num, 0f);
            if (track != null)
            {
                track.values = (float[])track.values.Clone();
                for (int num2 = 0; num2 + 3 < track.values.Length; num2 += 4)
                {
                    Quaternion quaternion2 = quaternion * new Quaternion(track.values[num2], track.values[num2 + 1], track.values[num2 + 2], track.values[num2 + 3]);
                    ref float reference = ref track.values[num2];
                    ref float reference2 = ref track.values[num2 + 1];
                    ref float reference3 = ref track.values[num2 + 2];
                    ref float reference4 = ref track.values[num2 + 3];
                    float x = quaternion2.x;
                    float y = quaternion2.y;
                    float z = quaternion2.z;
                    float w = quaternion2.w;
                    reference = x;
                    reference2 = y;
                    reference3 = z;
                    reference4 = w;
                }
            }
            if (track2 != null)
            {
                track2.values = (float[])track2.values.Clone();
                for (int num3 = 0; num3 + 2 < track2.values.Length; num3 += 3)
                {
                    Vector3 vector2 = quaternion * new Vector3(track2.values[num3], track2.values[num3 + 1], track2.values[num3 + 2]);
                    ref float reference3 = ref track2.values[num3];
                    ref float reference2 = ref track2.values[num3 + 1];
                    ref float reference5 = ref track2.values[num3 + 2];
                    float w = vector2.x;
                    float z = vector2.y;
                    float y = vector2.z;
                    reference3 = w;
                    reference2 = z;
                    reference5 = y;
                }
            }
        }
        if (track2 == null)
        {
            return;
        }
        times = track2.times;
        if (times == null || times.Length <= 0)
        {
            return;
        }
        float num4 = (human ? av.humanLegs : 1f);
        float num5 = s.heightOffset / Mathf.Max(0.0001f, num4);
        float num6 = 0f;
        float num7 = 0f;
        if (s.heightBasis == HeightBasis.CenterOfMass)
        {
            num5 += (float)(human ? 1 : 0) - track2.values[1];
        }
        else if (s.heightBasis == HeightBasis.Feet && human)
        {
            HumanRig rig = av.Rig();
            Span<float> o = stackalloc float[4];
            Quaternion[] turn = new Quaternion[rig.bones.Length];
            int i;
            for (i = 0; i < turn.Length; i++)
            {
                turn[i] = Quaternion.identity;
                int hint = 0;
                Track track3 = tracks.Find((Track t) => t.path == "#" + rig.bones[i] && t.kind == TrackKind.Rotation);
                if (track3 != null)
                {
                    track3.Sample(0f, ref hint, o);
                    turn[i] = new Quaternion(o[0], o[1], o[2], o[3]);
                }
            }
            rig.Pose((int num12) => turn[num12], new Vector3(track2.values[0], track2.values[1], track2.values[2]), move: true);
            float num8 = float.MaxValue;
            float num9 = float.MaxValue;
            string[] array = new string[4] { "LeftFoot", "RightFoot", "LeftToes", "RightToes" };
            foreach (string key in array)
            {
                if (av.human.TryGetValue(key, out var value))
                {
                    num8 = Mathf.Min(num8, rig.wp[rig.index[value]].y);
                }
            }
            rig.Reset();
            rig.Solve();
            array = new string[4] { "LeftFoot", "RightFoot", "LeftToes", "RightToes" };
            foreach (string key2 in array)
            {
                if (av.human.TryGetValue(key2, out var value2))
                {
                    num9 = Mathf.Min(num9, rig.wp[rig.index[value2]].y);
                }
            }
            if (num8 < float.MaxValue)
            {
                num5 += (num9 - num8) / num4;
            }
        }
        if (s.planeBasis == PlaneBasis.CenterOfMass)
        {
            num6 = 0f - track2.values[0];
            num7 = 0f - track2.values[2];
        }
        if (num6 != 0f || num5 != 0f || num7 != 0f)
        {
            track2.values = (float[])track2.values.Clone();
            for (int num11 = 0; num11 + 2 < track2.values.Length; num11 += 3)
            {
                track2.values[num11] += num6;
                track2.values[num11 + 1] += num5;
                track2.values[num11 + 2] += num7;
            }
        }
    }

    public (float turn, float height, float place, float pose) LoopGap(string hip = "#Hips", float from = 0f, float to = -1f)
    {
        if (to < 0f)
        {
            to = length;
        }
        float item = 0f;
        float item2 = 0f;
        float item3 = 0f;
        float num = 0f;
        Span<float> o = stackalloc float[4];
        Span<float> o2 = stackalloc float[4];
        foreach (Track track in tracks)
        {
            if (track.times.Length < 2)
            {
                continue;
            }
            TrackKind kind = track.kind;
            if ((kind != TrackKind.Position && kind != TrackKind.Rotation) || (track.kind == TrackKind.Position && track.path != hip))
            {
                continue;
            }
            int hint = 0;
            track.Sample(from, ref hint, o);
            hint = 0;
            track.Sample(to, ref hint, o2);
            if (track.kind == TrackKind.Rotation)
            {
                Quaternion quaternion = new Quaternion(o[0], o[1], o[2], o[3]);
                Quaternion quaternion2 = new Quaternion(o2[0], o2[1], o2[2], o2[3]);
                if (track.path == hip)
                {
                    Vector3 vector = quaternion * Vector3.forward;
                    Vector3 vector2 = quaternion2 * Vector3.forward;
                    item = MathF.Abs(Mathf.DeltaAngle(MathF.Atan2(vector.x, vector.z) * (180f / (float)Math.PI), MathF.Atan2(vector2.x, vector2.z) * (180f / (float)Math.PI)));
                }
                else
                {
                    num = Mathf.Max(num, Quaternion.Angle(quaternion, quaternion2));
                }
            }
            else
            {
                item2 = MathF.Abs(o[1] - o2[1]);
                item3 = new Vector2(o[0] - o2[0], o[2] - o2[2]).magnitude;
            }
        }
        return (turn: item, height: item2, place: item3, pose: num);
    }

    public void EnsureQuaternionContinuity()
    {
    }
}
public enum HumanBodyBones { Hips, LeftUpperLeg, RightUpperLeg, LeftLowerLeg, RightLowerLeg, LeftFoot, RightFoot, Spine, Chest, Neck, Head, LeftShoulder, RightShoulder, LeftUpperArm, RightUpperArm, LeftLowerArm, RightLowerArm, LeftHand, RightHand, LeftToes, RightToes, LeftEye, RightEye, Jaw, LeftThumbProximal, LeftThumbIntermediate, LeftThumbDistal, LeftIndexProximal, LeftIndexIntermediate, LeftIndexDistal, LeftMiddleProximal, LeftMiddleIntermediate, LeftMiddleDistal, LeftRingProximal, LeftRingIntermediate, LeftRingDistal, LeftLittleProximal, LeftLittleIntermediate, LeftLittleDistal, RightThumbProximal, RightThumbIntermediate, RightThumbDistal, RightIndexProximal, RightIndexIntermediate, RightIndexDistal, RightMiddleProximal, RightMiddleIntermediate, RightMiddleDistal, RightRingProximal, RightRingIntermediate, RightRingDistal, RightLittleProximal, RightLittleIntermediate, RightLittleDistal, UpperChest, LastBone }
/// The bones of a model, and for a humanoid which of them is which part of the body.
public sealed class Avatar : Asset {
    public string root = "", problem; public HumanDescription humanDescription => AvatarBuilder.Describe(this); public bool isValid => bones.Count > 0; public bool isHuman { get; private set; } public readonly Dictionary<string, string> human = new(); internal sealed class Bone { public string path, parent; public Vector3 p, s; public Quaternion r; } internal readonly List<Bone> bones = new(); internal readonly Dictionary<string, int> index = new(); Quaternion[] tpose; /// How high the middle of the mass is in the T-pose, as Unity measures a humanoid. humanLegs is how far the hips are above the feet, which body motion of this engine is counted in.
    public float humanScale { get; private set; } = 1; internal float humanLegs { get; private set; } = 1; HumanRig rig;
    public static readonly HumanBodyBones[] Needed = [HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Head, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot];
    internal static HumanBodyBones ParentOf(HumanBodyBones b) => b switch { HumanBodyBones.Hips => HumanBodyBones.LastBone, HumanBodyBones.LeftUpperLeg or HumanBodyBones.RightUpperLeg or HumanBodyBones.Spine => HumanBodyBones.Hips, HumanBodyBones.LeftLowerLeg => HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightLowerLeg => HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftFoot => HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightFoot => HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftToes => HumanBodyBones.LeftFoot, HumanBodyBones.RightToes => HumanBodyBones.RightFoot, HumanBodyBones.Chest => HumanBodyBones.Spine, HumanBodyBones.UpperChest => HumanBodyBones.Chest, HumanBodyBones.Neck or HumanBodyBones.LeftShoulder or HumanBodyBones.RightShoulder => HumanBodyBones.UpperChest, HumanBodyBones.Head => HumanBodyBones.Neck, HumanBodyBones.LeftEye or HumanBodyBones.RightEye or HumanBodyBones.Jaw => HumanBodyBones.Head, HumanBodyBones.LeftUpperArm => HumanBodyBones.LeftShoulder, HumanBodyBones.RightUpperArm => HumanBodyBones.RightShoulder, HumanBodyBones.LeftLowerArm => HumanBodyBones.LeftUpperArm, HumanBodyBones.RightLowerArm => HumanBodyBones.RightUpperArm, HumanBodyBones.LeftHand => HumanBodyBones.LeftLowerArm, HumanBodyBones.RightHand => HumanBodyBones.RightLowerArm, >= HumanBodyBones.LeftThumbProximal and <= HumanBodyBones.RightLittleDistal => ((int)b - (int)HumanBodyBones.LeftThumbProximal) % 3 != 0 ? b - 1 : b < HumanBodyBones.RightThumbProximal ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand, _ => HumanBodyBones.LastBone };
    static string PathOf(Transform t, Transform root) { var l = new List<string>(); for (; !ReferenceEquals(t, root); t = t.parentRaw) l.Insert(0, t.name); return string.Join("/", l); } /// How the top object of the file itself is turned and scaled. A file with one top object keeps that on the model's own object, and the body stands in the space around it.
    internal Quaternion seatR = Quaternion.identity; internal Vector3 seatS = Vector3.one;
    internal void Learn(Transform r, bool file = false) { bones.Clear(); index.Clear(); rig = null; seatR = file ? r.localRotation.normalized : Quaternion.identity; seatS = file && r.localScale is var ss && ss.x * ss.y * ss.z != 0 ? ss : Vector3.one; void Go(Transform t) { if (!ReferenceEquals(t, r)) { var p = PathOf(t, r); index[p] = bones.Count; bones.Add(new() { path = p, parent = ReferenceEquals(t.parentRaw, r) ? "" : PathOf(t.parentRaw, r), p = t.localPosition, r = t.localRotation, s = t.localScale }); } foreach (var k in t.kids) Go(k); } Go(r); }
    /// Files of Unity name a bone without its place in the tree; here the place is looked up.
    internal string Whole(string bone) => index.ContainsKey(bone) ? bone : bones.Find(b => b.path.EndsWith(bone) && b.path.Length > bone.Length && b.path[^(bone.Length + 1)] == '/')?.path ?? bone;
    internal HumanSettings Whole(HumanSettings h) { if (h.pose.Count == 0 || h.pose.All(p => index.ContainsKey(p.bone))) return h; var tail = bones.GroupBy(b => b.path[(b.path.LastIndexOf('/') + 1)..]).ToDictionary(g => g.Key, g => g.First().path); return h.With(h.pose.Select(p => index.ContainsKey(p.bone) ? p : tail.TryGetValue(p.bone, out var w) ? new PosePick { bone = w, rotation = p.rotation } : null).Where(p => p != null).ToList()); }
    internal bool Between(string path) { if (!isHuman || !human.TryGetValue("Hips", out var h)) return false; return path == h || human.Values.Any(v => v.StartsWith(path + "/")); }
    /// Finds the parts of the body by the names and the tree of the bones, or takes the given choice.
    
    Vector3 World(Bone b) { Vector3 p = b.p; for (var k = b; k.parent != ""; ) { k = bones[index[k.parent]]; p = k.p + k.r * Vector3.Scale(k.s, p); } return seatR * Vector3.Scale(seatS, p); }
    /// The rest pose turned into a clean T: arms straight out to the sides, legs straight down.
    private void TPose()
{
    rig = new HumanRig(this, null);
    rig.Reset();
    rig.Solve();
    Vector3 vector = ((human.TryGetValue("LeftUpperLeg", out var value) && human.TryGetValue("RightUpperLeg", out var value2)) ? (rig.wp[index[value]] - rig.wp[index[value2]]) : Vector3.left);
    Vector3 vector2 = new Vector3(vector.x, 0f, vector.z).normalized;
    if (vector2 == Vector3.zero)
    {
        vector2 = Vector3.left;
    }
    face = Quaternion.LookRotation(Vector3.Cross(-vector2, Vector3.up), Vector3.up);
    if (set.pose.Count > 0)
    {
        foreach (PosePick item in set.pose)
        {
            if (index.TryGetValue(item.bone, out var value3))
            {
                rig.lr[value3] = item.rotation;
            }
        }
        rig.Solve();
    }
    else
    {
        (string, Vector3)[] array = new (string, Vector3)[2]
        {
            ("Left", vector2),
            ("Right", -vector2)
        };
        for (int i = 0; i < array.Length; i++)
        {
            var (s, dir) = array[i];
            Aim(B("UpperArm"), B("LowerArm"), dir);
            Aim(B("LowerArm"), B("Hand"), dir);
            if (human.ContainsKey(s + "MiddleProximal"))
            {
                Aim(B("Hand"), B("MiddleProximal"), dir);
            }
            string[] array2 = new string[4] { "Index", "Middle", "Ring", "Little" };
            foreach (string text in array2)
            {
                Aim(B(text + "Proximal"), B(text + "Intermediate"), dir);
                Aim(B(text + "Intermediate"), B(text + "Distal"), dir);
            }
            Aim(B("UpperLeg"), B("LowerLeg"), Vector3.down);
            Aim(B("LowerLeg"), B("Foot"), Vector3.down);
            HumanBodyBones B(string n)
            {
                return Enum.Parse<HumanBodyBones>(s + n);
            }
        }
    }
    tpose = (Quaternion[])rig.wr.Clone();
    Vector3 vector3 = rig.wp[index[human["Hips"]]];
    float num = Mathf.Min(rig.wp[index[human["LeftFoot"]]].y, rig.wp[index[human["RightFoot"]]].y);
    // a model mostly stands on its own zero; one that hangs around its middle is measured from its feet
    bool stands = num > -0.05f * vector3.y && num < 0.3f * vector3.y;
    humanLegs = Mathf.Max(0.0001f, stands ? vector3.y : vector3.y - num);
    rig = new HumanRig(this, tpose);
    Axes = rig.Measure();
    humanScale = Axes.scale;
    void Aim(HumanBodyBones a, HumanBodyBones b, Vector3 b2)
    {
        if (human.TryGetValue(a.ToString(), out var value4) && human.TryGetValue(b.ToString(), out var value5))
        {
            int num2 = index[value4];
            int num3 = index[value5];
            Vector3 a2 = rig.wp[num3] - rig.wp[num2];
            if (!(a2.sqrMagnitude < 1E-10f))
            {
                Quaternion quaternion = Quaternion.FromToRotation(a2, b2);
                Quaternion q = ((bones[num2].parent == "") ? seatR : rig.wr[index[bones[num2].parent]]);
                rig.lr[num2] = (Quaternion.Inverse(q) * (quaternion * rig.wr[num2])).normalized;
                rig.Solve();
            }
        }
    }
} internal HumanRig Rig() => new(this, tpose);

    internal HumanSettings set = new HumanSettings();

    private Quaternion face = Quaternion.identity;

    internal Quaternion ToBody(Quaternion q)
    {
        return Quaternion.Inverse(face) * q * face;
    }

    internal Quaternion FromBody(Quaternion q)
    {
        return face * q * Quaternion.Inverse(face);
    }

    internal Vector3 FromBody(Vector3 v)
    {
        return face * v;
    }

    internal BodyAxes Axes { get; private set; }

    internal Vector3 ToBody(Vector3 v)
    {
        return Quaternion.Inverse(face) * v;
    }

    internal Quaternion[] RestTurns()
    {
        new HumanRig(this, null);
        Quaternion[] array = new Quaternion[bones.Count];
        for (int i = 0; i < array.Length; i++)
        {
            string parent = bones[i].parent;
            ref Quaternion reference = ref array[i];
            Quaternion quaternion;
            if (tpose == null)
            {
                quaternion = bones[i].r;
            }
            else
            {
                quaternion = ((parent == "") ? tpose[i] : (Quaternion.Inverse(tpose[index[parent]]) * tpose[i]).normalized);
            }
            reference = quaternion;
        }
        return array;
    }

    internal Avatar With(Dictionary<string, string> chosen, HumanSettings h)
    {
        Avatar avatar = new Avatar
        {
            name = name,
            root = root,
            set = h
        };
        foreach (Bone bone in bones)
        {
            avatar.index[bone.path] = avatar.bones.Count;
            avatar.bones.Add(bone);
        }
        avatar.MakeHuman(null, chosen);
        return avatar;
    }

    internal Dictionary<string, string> Faults()
    {
        Dictionary<string, string> dictionary = new Dictionary<string, string>();
        HumanBodyBones[] needed = Needed;
        for (int i = 0; i < needed.Length; i++)
        {
            HumanBodyBones humanBodyBones = needed[i];
            if (!human.ContainsKey(humanBodyBones.ToString()))
            {
                dictionary[humanBodyBones.ToString()] = "is needed";
            }
        }
        foreach (KeyValuePair<string, string> item in human)
        {
            var (k, v) = item;
            if (human.Any((KeyValuePair<string, string> o) => o.Key != k && o.Value == v))
            {
                dictionary[k] = "the same bone is used twice";
            }
            else if (!(k == "Hips"))
            {
                HumanBodyBones humanBodyBones2 = ParentOf(Enum.Parse<HumanBodyBones>(k));
                while (humanBodyBones2 != HumanBodyBones.LastBone && !human.ContainsKey(humanBodyBones2.ToString()))
                {
                    humanBodyBones2 = ParentOf(humanBodyBones2);
                }
                if (humanBodyBones2 != HumanBodyBones.LastBone && !v.StartsWith(human[humanBodyBones2.ToString()] + "/"))
                {
                    dictionary[k] = "has to be below " + humanBodyBones2;
                }
            }
        }
        return dictionary;
    }

    internal void MakeHuman(Transform r, Dictionary<string, string> chosen, HumanSettings h = null)
    {
        if (h != null)
        {
            set = h;
        }
        human.Clear();
        isHuman = false;
        problem = null;
        rig = null;
        foreach (var (key, text3) in chosen ?? HumanNames.Guess(bones.Select((Bone b) => b.path).ToArray(), bones.ToDictionary((Bone b) => b.path, World)))
        {
            if (index.ContainsKey(text3))
            {
                human[key] = text3;
            }
        }
        HumanBodyBones[] array = Needed.Where((HumanBodyBones b) => !human.ContainsKey(b.ToString())).ToArray();
        if (array.Length != 0)
        {
            problem = "These parts of the body were not found: " + string.Join(", ", array);
            return;
        }
        string[] array2 = human.Keys.ToArray();
        foreach (string text4 in array2)
        {
            if (!(text4 == "Hips"))
            {
                HumanBodyBones humanBodyBones = ParentOf(Enum.Parse<HumanBodyBones>(text4));
                while (humanBodyBones != HumanBodyBones.LastBone && !human.ContainsKey(humanBodyBones.ToString()))
                {
                    humanBodyBones = ParentOf(humanBodyBones);
                }
                if (humanBodyBones != HumanBodyBones.LastBone && !human[text4].StartsWith(human[humanBodyBones.ToString()] + "/"))
                {
                    problem = $"{text4} has to be under {humanBodyBones} in the bone tree";
                    return;
                }
            }
        }
        isHuman = true;
        TPose();
    }
}
/// Works out body movement relative to the T-pose, and back.
sealed class HumanRig {
    readonly Avatar av; readonly Quaternion[] tp; readonly int[] par; internal readonly Dictionary<string, int> index; internal readonly Vector3[] lp, wp, ls; internal readonly Quaternion[] lr, wr; internal readonly string[] bones; readonly int[] at, up; internal readonly Quaternion[] norm; readonly Quaternion[] delta; internal Vector3 hips; readonly float scale; readonly int[] role;
    internal HumanRig(Avatar a, Quaternion[] t) { av = a; tp = t; index = a.index; int n = a.bones.Count; lp = new Vector3[n]; wp = new Vector3[n]; ls = new Vector3[n]; lr = new Quaternion[n]; wr = new Quaternion[n]; par = a.bones.Select(b => b.parent == "" ? -1 : a.index[b.parent]).ToArray(); bones = Enum.GetValues<HumanBodyBones>().OrderBy(Depth).Select(b => b.ToString()).Where(a.human.ContainsKey).ToArray(); at = bones.Select(b => a.index[a.human[b]]).ToArray(); up = bones.Select(b => { var p = Avatar.ParentOf(Enum.Parse<HumanBodyBones>(b)); while (p != HumanBodyBones.LastBone && !a.human.ContainsKey(p.ToString())) p = Avatar.ParentOf(p); return Array.IndexOf(bones, p.ToString()); }).ToArray(); norm = new Quaternion[bones.Length]; delta = new Quaternion[bones.Length]; scale = a.humanLegs; role = new int[n]; Array.Fill(role, -1); for (int i = 0; i < at.Length; i++) role[at[i]] = i; Reset(); }
    static int Depth(HumanBodyBones b) { int d = 0; while (b != HumanBodyBones.LastBone && d < 20) { b = Avatar.ParentOf(b); d++; } return d; }
    /// The axes of the bones of this body, taken from its T-pose.
    internal BodyAxes Measure() { Reset(); for (int i = 0; i < lp.Length; i++) lr[i] = par[i] < 0 ? (Quaternion.Inverse(av.seatR) * tp[i]).normalized : (Quaternion.Inverse(tp[par[i]]) * tp[i]).normalized; Solve(); var a = new BodyAxes(av, bones, up, at.Select(k => av.ToBody(wp[k])).ToArray()); Reset(); return a; }
    /// Where the middle of the mass of the body is and which way it looks, and its muscles, as Unity gives them. Ask after Normalise. And the way back.
    internal (Vector3 p, Quaternion q) Muscles(Span<float> m) { var t = (Quaternion[])norm.Clone(); av.Axes.Share(t, av.set, false); for (int i = 1; i < bones.Length; i++) av.Axes.To(i, t[i], m); return av.Axes.Body(at.Select(k => wp[k]).ToArray(), delta); }
    internal void Flex(ReadOnlySpan<float> m, Vector3 p, Quaternion q) { var t = new Quaternion[bones.Length]; av.Axes.Pose(m, p, q, t, out var h); Pose(i => t[i], h / scale, move: true); }
    internal void Reset() { for (int i = 0; i < lp.Length; i++) { var b = av.bones[i]; lp[i] = b.p; lr[i] = b.r; ls[i] = b.s; } } internal void Solve() { for (int i = 0; i < lp.Length; i++) { int p = par[i]; if (p < 0) { wp[i] = av.seatR * Vector3.Scale(av.seatS, lp[i]); wr[i] = (av.seatR * lr[i]).normalized; } else { wr[i] = (wr[p] * lr[i]).normalized; wp[i] = wp[p] + wr[p] * Vector3.Scale(Full(p), lp[i]); } } } Vector3 Full(int i) { var s = ls[i]; for (int p = par[i]; p >= 0; p = par[p]) s = Vector3.Scale(s, ls[p]); return Vector3.Scale(s, av.seatS); }
    internal void Normalise()
{
    for (int i = 0; i < at.Length; i++)
    {
        delta[i] = (wr[at[i]] * Quaternion.Inverse(tp[at[i]])).normalized;
        norm[i] = ((up[i] < 0) ? delta[i] : (Quaternion.Inverse(delta[up[i]]) * delta[i]).normalized);
        if (!av.set.Plain)
        {
            norm[i] = av.Axes.Fit(i, norm[i], back: true);
        }
    }
    hips = wp[at[0]] / scale;
}
    /// Turns normalised body rotations into this skeleton's local ones. Bones between the named parts keep their rest pose.
     static Vector3 Div(Vector3 a, Vector3 b) => new(b.x == 0 ? 0 : a.x / b.x, b.y == 0 ? 0 : a.y / b.y, b.z == 0 ? 0 : a.z / b.z);

    private Quaternion[] want;

    private int Role(string n)
    {
        return Array.IndexOf(bones, n);
    }

    private void Share()
    {
        HumanSettings set = av.set;
        av.Axes.Share(want, set, true);
        if (!(set.feetSpacing > 0f))
        {
            return;
        }
        int num4 = Role("LeftUpperLeg");
        if (num4 < 0)
        {
            return;
        }
        int num5 = Role("RightUpperLeg");
        if (num5 < 0)
        {
            return;
        }
        float num6 = set.feetSpacing * 12f;
        Vector3 axis = av.FromBody(Vector3.forward);
        want[num4] = Quaternion.AngleAxis(0f - num6, axis) * want[num4];
        want[num5] = Quaternion.AngleAxis(num6, axis) * want[num5];
        (string, float)[] array = new (string, float)[2]
        {
            ("LeftFoot", num6),
            ("RightFoot", 0f - num6)
        };
        for (int j = 0; j < array.Length; j++)
        {
            (string, float) tuple = array[j];
            string item = tuple.Item1;
            float item2 = tuple.Item2;
            int num7 = Role(item);
            if (num7 >= 0)
            {
                want[num7] = Quaternion.AngleAxis(item2, axis) * want[num7];
            }
        }
    }

    internal void Pose(Func<int, Quaternion> from, Vector3 hip, bool move)
    {
        if (want == null)
        {
            want = new Quaternion[bones.Length];
        }
        for (int i = 0; i < want.Length; i++)
        {
            want[i] = (av.set.Plain ? from(i) : av.Axes.Fit(i, from(i), back: false));
        }
        Share();
        Func<int, Quaternion> func = (int num4) => want[num4];
        for (int num = 0; num < lp.Length; num++)
        {
            int num2 = par[num];
            int num3 = role[num];
            if (num3 >= 0)
            {
                delta[num3] = ((up[num3] < 0) ? func(num3) : (delta[up[num3]] * func(num3)).normalized);
                wr[num] = (delta[num3] * tp[num]).normalized;
                lr[num] = ((num2 < 0) ? (Quaternion.Inverse(av.seatR) * wr[num]).normalized : (Quaternion.Inverse(wr[num2]) * wr[num]).normalized);
                if ((num3 == 0) & move)
                {
                    Vector3 vector = hip * scale;
                    lp[num] = ((num2 < 0) ? Div(Quaternion.Inverse(av.seatR) * vector, av.seatS) : Div(Quaternion.Inverse(wr[num2]) * (vector - wp[num2]), Full(num2)));
                }
            }
            else
            {
                wr[num] = ((num2 < 0) ? (av.seatR * lr[num]).normalized : (wr[num2] * lr[num]).normalized);
            }
            wp[num] = ((num2 < 0) ? av.seatR * Vector3.Scale(av.seatS, lp[num]) : (wp[num2] + wr[num2] * Vector3.Scale(Full(num2), lp[num])));
        }
    }
}
/// Recognises the bone names of the common tools: Mixamo, Blender, Unreal, 3ds Max Biped, Maya, VRM, Rigify.
static class HumanNames {
    static string Clean(string p) { var n = p[(p.LastIndexOf('/') + 1)..]; int c = n.LastIndexOf(':'); if (c >= 0) n = n[(c + 1)..]; n = System.Text.RegularExpressions.Regex.Replace(n, @"^(mixamorig\d*|Bip0*\d*|ValveBiped|DEF[-_]|ORG[-_]|CC_Base_|J_Bip_|J_Adj_|Character\d*_|jnt_|joint_|bone_)", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase); n = System.Text.RegularExpressions.Regex.Replace(n, "([a-z])([A-Z])", "$1 $2"); return n.ToLowerInvariant(); }
    static (string side, string core) Side(string n) { var t = System.Text.RegularExpressions.Regex.Split(n, @"[\s_.\-]+").Where(x => x != "").ToList(); string s = ""; for (int i = 0; i < t.Count; i++) { if (t[i] is "l" or "left") s = "Left"; else if (t[i] is "r" or "right") s = "Right"; else continue; t.RemoveAt(i); break; } var j = string.Concat(t); if (s == "") { if (j.StartsWith("left")) { s = "Left"; j = j[4..]; } else if (j.StartsWith("right")) { s = "Right"; j = j[5..]; } else if (j.EndsWith("left")) { s = "Left"; j = j[..^4]; } else if (j.EndsWith("right")) { s = "Right"; j = j[..^5]; } } return (s, j); }
    static readonly (string part, string[] names)[] sided = [("UpperLeg", ["upleg", "upperleg", "thigh", "legupper", "hip", "femur", "thighstretch"]), ("LowerLeg", ["lowerleg", "calf", "shin", "knee", "leglower", "leg", "legstretch", "tibia"]), ("Foot", ["foot", "ankle"]), ("Toes", ["toebase", "toe", "toes", "ball", "toe0"]), ("Shoulder", ["shoulder", "clavicle", "collar"]), ("UpperArm", ["upperarm", "uparm", "armupper", "arm", "armstretch", "bicep"]), ("LowerArm", ["forearm", "lowerarm", "elbow", "armlower", "forearmstretch"]), ("Hand", ["hand", "wrist"]), ("Eye", ["eye", "eyeball"])];
    public static Dictionary<string, string> Guess(string[] paths, Dictionary<string, Vector3> at) { var r = new Dictionary<string, string>(); var l = paths.Select(p => (p, n: Clean(p), s: Side(Clean(p)))).ToArray(); void Set(string k, string p) { if (p != null && !r.ContainsKey(k)) r[k] = p; }
        string Num(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"0+(\d)", "$1"); foreach (var (part, names) in sided) foreach (var side in new[] { "Left", "Right" }) foreach (var n in names) { var h = l.FirstOrDefault(x => x.s.side == side && (Num(x.s.core) == n || Num(x.s.core) == n + "1")).p; if (h != null) { Set(side + part, h); break; } }
        string First(params string[] n) => n.Select(k => l.FirstOrDefault(x => x.s.side == "" && Num(x.s.core) == k).p).FirstOrDefault(x => x != null); Set("Hips", First("hips", "pelvis", "hip", "root hips", "cog")); Set("Head", First("head", "head1")); Set("Neck", First("neck", "neck1", "necktwist1")); Set("Jaw", First("jaw", "jawroot"));
        if (!r.ContainsKey("Hips") && r.TryGetValue("LeftUpperLeg", out var a) && r.TryGetValue("RightUpperLeg", out var b)) { var c = a; while (c.Contains('/') && !b.StartsWith((c = c[..c.LastIndexOf('/')]) + "/")) { } if (b.StartsWith(c + "/")) Set("Hips", c); }
        // the spine is whatever lies between the hips and the neck or head
        var top = r.GetValueOrDefault("Neck") ?? r.GetValueOrDefault("Head"); if (r.TryGetValue("Hips", out var hp) && top != null && top.StartsWith(hp + "/")) { var chain = new List<string>(); for (var c = top[..top.LastIndexOf('/')]; c.Length > hp.Length; c = c[..c.LastIndexOf('/')]) chain.Insert(0, c); if (r.TryGetValue("LeftUpperArm", out var ua)) { int k = chain.FindLastIndex(c => ua.StartsWith(c + "/")); if (k >= 0) chain = chain.Take(k + 1).ToList(); } if (chain.Count > 0) Set("Spine", chain[0]); if (chain.Count == 2) Set("Chest", chain[1]); else if (chain.Count >= 3) { Set("Chest", chain[chain.Count - 2]); Set("UpperChest", chain[^1]); if (chain.Count > 3) { r["Chest"] = chain[1]; } } } else Set("Spine", First("spine", "spine1", "abdomen", "torso"));
        // the shoulder and the arm share words in some rigs: put them right by the tree
        foreach (var side in new[] { "Left", "Right" }) { if (r.TryGetValue(side + "LowerArm", out var la) && la.Contains('/')) { var pa = la[..la.LastIndexOf('/')]; if (r.TryGetValue(side + "UpperArm", out var u) && !la.StartsWith(u + "/")) r[side + "UpperArm"] = pa; } if (r.TryGetValue(side + "Shoulder", out var sh) && r.TryGetValue(side + "UpperArm", out var u2) && !u2.StartsWith(sh + "/")) r.Remove(side + "Shoulder"); if (r.TryGetValue(side + "LowerLeg", out var ll) && r.TryGetValue(side + "UpperLeg", out var ul) && !ll.StartsWith(ul + "/")) r.Remove(side + "LowerLeg");
            if (!r.TryGetValue(side + "Hand", out var hand)) continue; foreach (var (fg, names) in new[] { ("Thumb", new[] { "thumb" }), ("Index", ["index", "fore", "point"]), ("Middle", ["middle", "mid"]), ("Ring", ["ring"]), ("Little", ["pinky", "little"]) }) { var f = l.Where(x => x.p.StartsWith(hand + "/") && names.Any(n => x.n.Contains(n)) && !x.n.Contains("metacarpal")).Select(x => x.p).OrderBy(p => p.Count(c => c == '/')).ToArray(); var parts = new[] { "Proximal", "Intermediate", "Distal" }; for (int i = 0; i < 3 && i < f.Length; i++) Set(side + fg + parts[i], f[i]); } }
        return r; }
}

/// The state of every animated value under one object, for mixing clips.
sealed partial class BonePose {
    internal readonly Transform root; internal readonly Transform[] t; readonly Dictionary<string, int> at = new(); internal readonly Vector3[] p, s; internal readonly Quaternion[] r; readonly bool[] touched; readonly Dictionary<(string, string, string), Prop> props = new(); internal readonly Avatar avatar; internal readonly HumanRig rig; internal readonly int[] rigAt; internal readonly Quaternion[] body; internal Vector3 hips; internal bool bodyOn; Vector3 hipsAcc; readonly Dictionary<string, int> bodyAt = new(); internal sealed class Prop { public bool whole; public Action<float> set; public Func<float> get; public float v, first; public bool on; }
    Vector3[] p0, s0; Quaternion[] r0;
    internal BonePose(Transform root, Avatar av) { this.root = root; avatar = av; var l = new List<Transform>(); void Go(Transform x, string path) { at.TryAdd(path, l.Count); l.Add(x); foreach (var k in x.kids) Go(k, path == "" ? k.name : path + "/" + k.name); } Go(root, ""); t = l.ToArray(); p = new Vector3[t.Length]; s = new Vector3[t.Length]; r = new Quaternion[t.Length]; touched = new bool[t.Length]; Read(); p0 = (Vector3[])p.Clone(); s0 = (Vector3[])s.Clone(); r0 = (Quaternion[])r.Clone(); if (av is { isHuman: true }) { rig = av.Rig(); rigAt = av.bones.Select(b => at.GetValueOrDefault(b.path, -1)).ToArray(); body = new Quaternion[rig.bones.Length]; for (int i = 0; i < body.Length; i++) { body[i] = Quaternion.identity; bodyAt["#" + rig.bones[i]] = i; } } }
    /// Where the object itself stands in this pose, also when single numbers are animated.
    internal (Vector3 p, Quaternion q) Root { get { var a = p[0]; var e = r[0].eulerAngles; bool turned = false; foreach (var ((path, type, name), x) in props) { if (path != "" || type != "Transform" || x is not { on: true }) continue; int i = name[^1] - 'x'; if (i is < 0 or > 2) continue; if (name.Contains("osition")) a[i] = x.v; else if (name.Contains("uler")) { e[i] = x.v; turned = true; } } return (a, turned ? Quaternion.Euler(e) : r[0]); } set { p[0] = value.p; r[0] = value.q; touched[0] = true; var e = value.q.eulerAngles; foreach (var ((path, type, name), x) in props) { if (path != "" || type != "Transform" || x == null) continue; int i = name[^1] - 'x'; if (i is < 0 or > 2) continue; if (name.Contains("osition")) { x.v = value.p[i]; } else if (name.Contains("uler")) x.v = e[i]; } } }
    internal bool Lost => t.Any(x => x.destroyed); internal int IndexOf(string path) => at.GetValueOrDefault(path, -1); internal void Read() { for (int i = 0; i < t.Length; i++) { p[i] = t[i].localPosition; r[i] = t[i].localRotation; s[i] = t[i].localScale; } foreach (var x in props.Values) if (x is { on: true }) { x.on = false; x.v = x.get(); } } /// Back to how the object was before any animation.
    internal void Rest() { Array.Copy(p0, p, p.Length); Array.Copy(r0, r, r.Length); Array.Copy(s0, s, s.Length); foreach (var x in props.Values) if (x != null) x.v = x.first; if (body != null) { Array.Fill(body, Quaternion.identity); hips = Vector3.zero; } bodyOn = false; }
    internal BonePose Copy() { var c = (BonePose)MemberwiseClone(); return c; } readonly Dictionary<AnimationClip, int[]> hints = new(); readonly Dictionary<AnimationClip, (int at, Prop p)[]> binds = new();
    (int at, Prop p)[] Bind(AnimationClip c) { if (binds.TryGetValue(c, out var b) && b.Length == c.tracks.Count) return b; b = c.tracks.Select(k => { if (k.kind != TrackKind.Float) return (k.path.StartsWith('#') ? bodyAt.GetValueOrDefault(k.path, -1) : at.GetValueOrDefault(k.path, -1), (Prop)null); var key = (k.path, k.type, k.property); if (!props.TryGetValue(key, out var pr)) { pr = at.TryGetValue(k.path, out int i) ? Make(t[i], k.type, k.property) : null; props[key] = pr; } return (-1, pr); }).ToArray(); hints[c] = new int[b.Length]; return binds[c] = b; }
    static Prop Make(Transform o, string type, string name) { if (type is "GameObject" && name is "m_IsActive" or "active") return P(() => o.gameObject.activeSelf ? 1 : 0, v => o.gameObject.SetActive(v > .5f)); var c = type == "Transform" ? o : o.gameObject.parts.FirstOrDefault(x => x.GetType().Name == type || x.GetType().FullName == type || x.GetType().BaseType?.Name == type); if (c == null) return null; if (name.StartsWith("blendShape.") && c is SkinnedMeshRenderer sm) { int i = sm.sharedMesh?.GetBlendShapeIndex(name[11..]) ?? -1; return i < 0 ? null : P(() => sm.GetBlendShapeWeight(i), v => sm.SetBlendShapeWeight(i, v)); } if (c is Renderer rd && name.StartsWith("material.")) { var part = name[9..].Split('.'); return P(() => 0, v => { var m = rd.material; if (m == null) return; var k = m.color; switch (part[^1]) { case "r": k.r = v; break; case "g": k.g = v; break; case "b": k.b = v; break; case "a": k.a = v; break; default: m.SetFloat(part[0], v); return; } m.color = k; }); }
        if (name.StartsWith("m_") && name.Length > 2) name = char.ToLowerInvariant(name[2]) + name[3..]; if (name.StartsWith("localEulerAnglesRaw")) name = "localEulerAngles" + name[19..]; var q = name.Split('.'); const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.IgnoreCase; MemberInfo M(Type t, string n) { for (; t != null; t = t.BaseType) if (((MemberInfo)t.GetField(n, F | BindingFlags.DeclaredOnly) ?? t.GetProperty(n, F | BindingFlags.DeclaredOnly)) is { } m) return m; return null; } static object G(MemberInfo m, object x) => m is FieldInfo f ? f.GetValue(x) : ((PropertyInfo)m).GetValue(x); static void S(MemberInfo m, object x, object v) { if (m is FieldInfo f) f.SetValue(x, v); else ((PropertyInfo)m).SetValue(x, v); } static Type T(MemberInfo m) => m is FieldInfo f ? f.FieldType : ((PropertyInfo)m).PropertyType; static object To(float v, Type t) => t == typeof(float) ? v : t == typeof(bool) ? v > .5f : t.IsEnum ? Enum.ToObject(t, (int)MathF.Round(v)) : typeof(Object).IsAssignableFrom(t) ? AssetTable.At(v) : Convert.ChangeType(v, t); static float From(object o) => o is bool b ? b ? 1 : 0 : o is Enum e ? Convert.ToInt32(e) : o is null or Object ? AssetTable.Of(o as Object) : Convert.ToSingle(o);
        var a = M(c.GetType(), q[0]); if (a == null) return null; if (q.Length == 1) { var one = P(() => From(G(a, c)), v => S(a, c, To(v, T(a)))); one.whole = typeof(Object).IsAssignableFrom(T(a)) || T(a).IsEnum; return one; } var d = M(T(a), q[1]); if (d == null) return null; return P(() => From(G(d, G(a, c))), v => { var x = G(a, c); S(d, x, To(v, T(d))); S(a, c, x); }); static Prop P(Func<float> g, Action<float> s) { float f = 0; try { f = g(); } catch (Exception) { } return new() { get = g, set = s, v = f, first = f }; } }
    /// Mixes one clip in. weight 1 replaces what is there; additive adds the change since the clip's first moment.
    internal void Apply(AnimationClip c, float time, float w, Func<int, bool> allow, bool add, bool rootMotion, Func<int, bool> bodyAllow = null, bool mirror = false)
{
    if (w <= 0f)
    {
        return;
    }
    c = c.For(avatar).Round;
    float additiveTime = c.additiveTime;
    if (c.body != null) { c.body.Ready(time); if (add) c.body.Ready(additiveTime); }
    (int, Prop)[] array = Bind(c);
    int[] array2 = hints[c];
    Span<float> o = stackalloc float[4];
    Span<float> o2 = stackalloc float[4];
    if (c.human && body != null && !bodyOn)
    {
        bodyOn = true;
    }
    bool flag = mirror ^ c.mirror;
    for (int i = 0; i < array.Length; i++)
    {
        Track track = c.tracks[i];
        if (track.times.Length == 0)
        {
            continue;
        }
        var (num, prop) = array[i];
        if (track.kind == TrackKind.Float)
        {
            if (prop == null || (allow != null && !allow(IndexOf(track.path))))
            {
                continue;
            }
            track.Sample(time, ref array2[i], o);
            prop.on = true;
            if (prop.whole)
            {
                if (w >= 0.5f)
                {
                    List<Object> refs = track.refs;
                    ref float v = ref prop.v;
                    float num2;
                    if (refs is not { Count: > 0 })
                    {
                        num2 = o[0];
                    }
                    else
                    {
                        num2 = ((o[0] >= 0f && o[0] < (float)refs.Count) ? AssetTable.Of(refs[(int)o[0]]) : 0f);
                    }
                    v = num2;
                }
            }
            else if (add)
            {
                int hint = 0;
                track.Sample(additiveTime, ref hint, o2);
                prop.v += (o[0] - o2[0]) * w;
            }
            else
            {
                prop.v += (o[0] - prop.v) * w;
            }
        }
        else
        {
            if (num < 0)
            {
                continue;
            }
            track.Sample(time, ref array2[i], o);
            if (track.path.Substring(0, Math.Min(1, track.path.Length)) == "#")
            {
                if (track.kind == TrackKind.Position)
                {
                    Vector3 vector = new Vector3(o[0], o[1], o[2]);
                    if (flag)
                    {
                        vector.x = 0f - vector.x;
                    }
                    if (add)
                    {
                        int hint2 = 0;
                        track.Sample(additiveTime, ref hint2, o2);
                        hips += (vector - new Vector3(flag ? (0f - o2[0]) : o2[0], o2[1], o2[2])) * w;
                    }
                    else if (bodyAllow == null || bodyAllow(0))
                    {
                        hips = Vector3.Lerp(hips, vector, w);
                    }
                    continue;
                }
                Quaternion quaternion = new Quaternion(o[0], o[1], o[2], o[3]);
                int num3 = num;
                if (flag)
                {
                    quaternion = new Quaternion(quaternion.x, 0f - quaternion.y, 0f - quaternion.z, quaternion.w);
                    num3 = Twin(num);
                    if (num3 < 0)
                    {
                        continue;
                    }
                }
                if (bodyAllow != null && !bodyAllow(num3))
                {
                    continue;
                }
                if (add)
                {
                    int hint3 = 0;
                    track.Sample(additiveTime, ref hint3, o2);
                    Quaternion q = new Quaternion(o2[0], o2[1], o2[2], o2[3]);
                    if (flag)
                    {
                        q = new Quaternion(q.x, 0f - q.y, 0f - q.z, q.w);
                    }
                    body[num3] *= Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(q) * quaternion, w);
                }
                else
                {
                    body[num3] = ((w >= 1f) ? quaternion : Quaternion.Slerp(body[num3], quaternion, w));
                }
            }
            else
            {
                if (allow != null && !allow(num))
                {
                    continue;
                }
                touched[num] = true;
                if (track.kind == TrackKind.Rotation)
                {
                    Quaternion quaternion2 = new Quaternion(o[0], o[1], o[2], o[3]);
                    if (add)
                    {
                        int hint4 = 0;
                        track.Sample(additiveTime, ref hint4, o2);
                        r[num] *= Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(new Quaternion(o2[0], o2[1], o2[2], o2[3])) * quaternion2, w);
                    }
                    else
                    {
                        r[num] = ((w >= 1f) ? quaternion2 : Quaternion.Slerp(r[num], quaternion2, w));
                    }
                    continue;
                }
                Vector3 vector2 = new Vector3(o[0], o[1], o[2]);
                Vector3[] array3 = ((track.kind == TrackKind.Position) ? p : s);
                if (add)
                {
                    int hint5 = 0;
                    track.Sample(additiveTime, ref hint5, o2);
                    array3[num] += (vector2 - new Vector3(o2[0], o2[1], o2[2])) * w;
                }
                else
                {
                    array3[num] = ((w >= 1f) ? vector2 : Vector3.Lerp(array3[num], vector2, w));
                }
            }
        }
    }
}
    int[] twins; int Twin(int j) { twins ??= rig.bones.Select(n => Array.IndexOf(rig.bones, n.StartsWith("Left") ? "Right" + n[4..] : n.StartsWith("Right") ? "Left" + n[5..] : n)).ToArray(); return twins[j]; }
    /// Gives the body pose to the skeleton's own bones.
    internal void Body_() { } internal void TakeRoot(int j, Vector3 move, float yaw) { var q = Quaternion.Euler(0, -yaw, 0); if (j < 0) { if (body == null) return; hips -= move; body[0] = q * body[0]; } else { p[j] -= move; r[j] = q * r[j]; } }
    internal void Body() { if (!bodyOn || rig == null) return; for (int i = 0; i < rigAt.Length; i++) if (rigAt[i] >= 0) { rig.lp[i] = p[rigAt[i]]; rig.lr[i] = r[rigAt[i]]; rig.ls[i] = s[rigAt[i]]; } rig.Pose(i => body[i], hips, true); for (int i = 0; i < rigAt.Length; i++) if (rigAt[i] >= 0) { r[rigAt[i]] = rig.lr[i]; p[rigAt[i]] = rig.lp[i]; touched[rigAt[i]] = true; } }
    internal void Write(bool all = true) { for (int i = 0; i < t.Length; i++) { if (!touched[i]) continue; var x = t[i]; if (x.localPosition != p[i]) x.localPosition = p[i]; x.localRotation = r[i]; if (x.localScale != s[i]) x.localScale = s[i]; } foreach (var x in props.Values) if (x is { on: true }) x.set(x.v); }
    internal void WriteAll() { for (int i = 0; i < t.Length; i++) { var x = t[i]; if (x.localPosition != p[i]) x.localPosition = p[i]; if (x.localRotation != r[i]) x.localRotation = r[i]; if (x.localScale != s[i]) x.localScale = s[i]; } foreach (var x in props.Values) if (x is { on: true }) x.set(x.v); }
    internal void Keep(BonePose o) { Array.Copy(o.p, p, p.Length); Array.Copy(o.r, r, r.Length); Array.Copy(o.s, s, s.Length); }
    internal void Blend(PoseShot o, float w) { for (int i = 0; i < p.Length; i++) { p[i] = Vector3.Lerp(o.p[i], p[i], w); r[i] = Quaternion.Slerp(o.r[i], r[i], w); s[i] = Vector3.Lerp(o.s[i], s[i], w); } if (body != null && o.body != null) { for (int i = 0; i < body.Length; i++) body[i] = Quaternion.Slerp(o.body[i], body[i], w); hips = Vector3.Lerp(o.hips, hips, w); bodyOn |= o.bodyOn; } foreach (var (k, v) in o.props) if (props.TryGetValue(k, out var x) && x != null) x.v = x.whole ? w >= .5f ? x.v : v : Mathf.Lerp(v, x.v, w); } /// Keeps this pose. An old one that nobody needs any more may be written over, so that figures don't leave garbage behind on every picture.
    internal PoseShot Shot(PoseShot old = null) { static T[] Same<T>(T[] from, T[] to) { if (from == null) return null; if (to == null || to.Length != from.Length || ReferenceEquals(to, from)) to = new T[from.Length]; Array.Copy(from, to, from.Length); return to; } old ??= new(); old.p = Same(p, old.p); old.r = Same(r, old.r); old.s = Same(s, old.s); old.body = Same(body, old.body); old.hips = hips; old.bodyOn = bodyOn; int n = 0; foreach (var (_, v) in props) if (v != null) n++; if (old.props == null || old.props.Length != n) old.props = new ((string, string, string), float)[n]; n = 0; foreach (var (k, v) in props) if (v != null) old.props[n++] = (k, v.v); return old; }

    internal Quaternion? RestTurn(Transform x)
    {
        int num = Array.IndexOf(t, x);
        if (num < 0)
        {
            return null;
        }
        Quaternion quaternion = r0[num];
        Transform parentRaw = x.parentRaw;
        while ((object)parentRaw != null && (object)parentRaw != root)
        {
            int num2 = Array.IndexOf(t, parentRaw);
            if (num2 >= 0)
            {
                quaternion = r0[num2] * quaternion;
            }
            parentRaw = parentRaw.parentRaw;
        }
        return quaternion;
    }

    internal float? RestHeight(Transform x)
    {
        int num = Array.IndexOf(t, x);
        if (num < 0)
        {
            return null;
        }
        Vector3 b = p0[num];
        Transform parentRaw = x.parentRaw;
        while ((object)parentRaw != null && (object)parentRaw != root)
        {
            int num2 = Array.IndexOf(t, parentRaw);
            if (num2 >= 0)
            {
                b = p0[num2] + r0[num2] * Vector3.Scale(s0[num2], b);
            }
            parentRaw = parentRaw.parentRaw;
        }
        return b.y;
    }
}
sealed class PoseShot { public Vector3[] p, s; public Quaternion[] r, body; public Vector3 hips; public bool bodyOn; public ((string, string, string), float)[] props; }
/// Chooses which objects, or which parts of the body, a layer may move.
public sealed partial class AvatarMask : Asset { public List<string> paths = new(); public bool body = true, head = true, leftLeg = true, rightLeg = true, leftArm = true, rightArm = true, leftFingers = true, rightFingers = true, root = true; internal bool Allows(string bone) => bone == "Hips" ? root : bone is "Spine" or "Chest" or "UpperChest" ? body : bone is "Neck" or "Head" or "LeftEye" or "RightEye" or "Jaw" ? head : bone.Contains("Leg") || bone.Contains("Foot") || bone.Contains("Toes") ? bone[0] == 'L' ? leftLeg : rightLeg : bone.Contains("Arm") || bone.Contains("Shoulder") || bone.EndsWith("Hand") ? bone[0] == 'L' ? leftArm : rightArm : bone[0] == 'L' ? leftFingers : rightFingers; }
