using System.Reflection; using Star3D; using Star3D.SceneManagement; using Star3D.Scripting; using Unity.Collections; using Unity.Entities; using Unity.Jobs; using Unity.Mathematics; using Unity.Transforms; using Unity.Scenes;
int bad = 0, n = 0; void Ok(string s, bool b, object got = null) { n++; if (!b) { bad++; Console.WriteLine($"FAIL {s}" + (got != null ? "  got " + got : "")); } }
var code = """
using System.Collections.Generic; using UnityEngine; using Unity.Burst; using Unity.Collections; using Unity.Entities; using Unity.Jobs; using Unity.Mathematics; using Unity.Transforms; using Unity.Scenes;
public struct RotationSpeed : IComponentData { public float RadiansPerSecond; }
public struct Spawner : IComponentData { public Entity Prefab; public float3 SpawnPosition; public float NextSpawnTime; public float SpawnRate; }
public struct Health : IComponentData, IEnableableComponent { public int Value; }
public struct Dead : IComponentData { }
public struct Team : ISharedComponentData { public int Id; }
public struct Way : IBufferElementData { public float3 At; }
public struct Score : IComponentData { public int Kills; public int Frames; }
public class Label : IComponentData { public string Text = ""; }
public class RotationSpeedAuthoring : MonoBehaviour
{
    public float DegreesPerSecond = 360.0f;
    class Baker : Baker<RotationSpeedAuthoring>
    {
        public override void Bake(RotationSpeedAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new RotationSpeed { RadiansPerSecond = math.radians(authoring.DegreesPerSecond) });
        }
    }
}
class SpawnerAuthoring : MonoBehaviour { public GameObject Prefab; public float SpawnRate; }
class SpawnerBaker : Baker<SpawnerAuthoring>
{
    public override void Bake(SpawnerAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.None);
        AddComponent(entity, new Spawner { Prefab = GetEntity(authoring.Prefab, TransformUsageFlags.Dynamic), SpawnPosition = authoring.transform.position, NextSpawnTime = 0.0f, SpawnRate = authoring.SpawnRate });
    }
}
[BurstCompile]
public partial struct RotationSystem : ISystem
{
    [BurstCompile] public void OnCreate(ref SystemState state) { state.RequireForUpdate<RotationSpeed>(); }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        float deltaTime = SystemAPI.Time.DeltaTime;
        foreach (var (transform, speed) in SystemAPI.Query<RefRW<LocalTransform>, RefRO<RotationSpeed>>())
            transform.ValueRW = transform.ValueRO.RotateY(speed.ValueRO.RadiansPerSecond * deltaTime);
    }
}
public partial struct SpawnerSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        foreach (RefRW<Spawner> spawner in SystemAPI.Query<RefRW<Spawner>>())
            if (spawner.ValueRO.NextSpawnTime < SystemAPI.Time.ElapsedTime)
            {
                Entity newEntity = state.EntityManager.Instantiate(spawner.ValueRO.Prefab);
                state.EntityManager.SetComponentData(newEntity, LocalTransform.FromPosition(spawner.ValueRO.SpawnPosition));
                spawner.ValueRW.NextSpawnTime = (float)SystemAPI.Time.ElapsedTime + spawner.ValueRO.SpawnRate;
            }
    }
}
[BurstCompile] public partial struct HurtJob : IJobEntity
{
    public int By; public EntityCommandBuffer.ParallelWriter Ecb;
    void Execute([ChunkIndexInQuery] int chunkIndex, Entity entity, ref Health health, in LocalTransform at)
    {
        health.Value -= By;
        if (health.Value <= 0) { Ecb.AddComponent<Dead>(chunkIndex, entity); Ecb.SetComponentEnabled<Health>(chunkIndex, entity, false); }
    }
}
[WithAll(typeof(Dead)), WithDisabled(typeof(Health))] public partial struct CountJob : IJobEntity { public NativeArray<int> Out; public void Execute([EntityIndexInQuery] int i, in LocalTransform t) { Out[0] += 1; Out[1] += i; } }
public partial struct SharedJob : IJobEntity { public NativeArray<int> Out; void Execute(in Team t, DynamicBuffer<Way> ways, EnabledRefRW<Health> on) { Out[t.Id] += ways.Length; } }
[UpdateInGroup(typeof(SimulationSystemGroup)), UpdateAfter(typeof(TransformSystemGroup))]
public partial struct HurtSystem : ISystem
{
    public static int Dead, Index; public static bool Go;
    public void OnUpdate(ref SystemState state)
    {
        if (!Go) return;
        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);
        new HurtJob { By = 10, Ecb = ecb.AsParallelWriter() }.ScheduleParallel();
        state.Dependency.Complete();
        var o = new NativeArray<int>(2, Allocator.TempJob); new CountJob { Out = o }.Run(); Dead = o[0]; Index = o[1]; o.Dispose();
    }
}
public partial class ScoreSystem : SystemBase
{
    public static string Order = ""; public static int Started, Stopped; EntityQuery all;
    protected override void OnCreate() { var e = EntityManager.CreateEntity(typeof(Score)); all = GetEntityQuery(ComponentType.ReadOnly<Health>()); RequireForUpdate<Score>(); }
    protected override void OnStartRunning() => Started++; protected override void OnStopRunning() => Stopped++;
    protected override void OnUpdate() { var s = SystemAPI.GetSingletonRW<Score>(); s.ValueRW.Frames++; Order += "S"; }
}
[UpdateBefore(typeof(ScoreSystem))] public partial class FirstSystem : SystemBase { protected override void OnUpdate() => ScoreSystem.Order += "F"; }
[UpdateAfter(typeof(ScoreSystem))] public partial class AfterSystem : SystemBase { protected override void OnUpdate() => ScoreSystem.Order += "A"; }
[UpdateInGroup(typeof(FixedStepSimulationSystemGroup))] public partial class StepSystem : SystemBase { public static int Steps; public static float Dt; protected override void OnUpdate() { Steps++; Dt = SystemAPI.Time.DeltaTime; } }
[DisableAutoCreation] public partial class NotMade : SystemBase { protected override void OnUpdate() => throw new System.Exception("no"); }
public readonly partial struct WalkAspect : IAspect { public readonly Entity Self; readonly RefRW<LocalTransform> at; readonly RefRO<RotationSpeed> speed; public float Speed => speed.ValueRO.RadiansPerSecond; public float3 Pos { get => at.ValueRO.Position; set => at.ValueRW.Position = value; } }
public partial struct WalkSystem : ISystem { public static int Seen; public static bool Go; public void OnUpdate(ref SystemState state) { if (!Go) return; foreach (var w in SystemAPI.Query<WalkAspect>()) { w.Pos += new float3(0, 0, w.Speed); Seen++; } foreach (var (label, e) in SystemAPI.Query<Label>().WithEntityAccess()) label.Text += "!" + e.Index; } }
public struct Tree { public BlobArray<int> Nums; public BlobPtr<float> One; public BlobString Name; }
public static class T
{
    public static List<string> Bad = new(); static void Ok(string s, bool b) { if (!b) Bad.Add(s); }
    public static int All()
    {
        var w = World.DefaultGameObjectInjectionWorld; var m = w.EntityManager; int n = 0;
        // basics
        var a = m.CreateEntity(typeof(LocalTransform), typeof(Health)); m.SetComponentData(a, new Health { Value = 25 }); Ok("set", m.GetComponentData<Health>(a).Value == 25); Ok("has", m.HasComponent<LocalTransform>(a) && !m.HasComponent<Dead>(a));
        m.AddComponentData(a, new RotationSpeed { RadiansPerSecond = 2 }); Ok("kept after a move", m.GetComponentData<Health>(a).Value == 25 && m.GetComponentData<RotationSpeed>(a).RadiansPerSecond == 2);
        m.AddBuffer<Way>(a); var b = m.GetBuffer<Way>(a); for (int i = 0; i < 20; i++) b.Add(new Way { At = i }); Ok("buffer", m.GetBuffer<Way>(a).Length == 20 && m.GetBuffer<Way>(a)[19].At.x == 19);
        m.AddSharedComponent(a, new Team { Id = 1 }); Ok("shared", m.GetSharedComponent<Team>(a).Id == 1 && m.GetBuffer<Way>(a).Length == 20); m.AddComponentData(a, new Label { Text = "hi" }); Ok("managed", m.GetComponentData<Label>(a).Text == "hi");
        var c = m.Instantiate(a); m.SetSharedComponent(c, new Team { Id = 2 }); m.GetBuffer<Way>(c).Add(default); Ok("copy", m.GetBuffer<Way>(c).Length == 21 && m.GetBuffer<Way>(a).Length == 20 && m.GetSharedComponent<Team>(a).Id == 1);
        m.SetComponentEnabled<Health>(c, false); var q = new EntityQueryBuilder(Allocator.Temp).WithAll<Health>().Build(m); Ok("enabled filter", q.CalculateEntityCount() == 1 && q.CalculateEntityCountWithoutFiltering() == 2); m.SetComponentEnabled<Health>(c, true); Ok("enabled again", q.CalculateEntityCount() == 2);
        q = m.CreateEntityQuery(typeof(Health), ComponentType.ReadOnly<Team>()); q.SetSharedComponentFilter(new Team { Id = 2 }); Ok("shared filter", q.CalculateEntityCount() == 1 && q.GetSingletonEntity() == c); q.ResetFilter();
        // command buffer with an entity made in it
        var ecb = new EntityCommandBuffer(Allocator.Temp); var x = ecb.CreateEntity(); ecb.AddComponent(x, new Health { Value = 5 }); var y = ecb.CreateEntity(); ecb.AddComponent(y, new Parent { Value = x }); var bb = ecb.AddBuffer<Way>(x); bb.Add(new Way { At = 3 }); ecb.DestroyEntity(c); ecb.Playback(m); ecb.Dispose();
        Ok("destroyed by buffer", !m.Exists(c)); var five = Entity.Null; foreach (var e in m.CreateEntityQuery(typeof(Health)).ToEntityArray(Allocator.Temp)) if (m.GetComponentData<Health>(e).Value == 5) five = e; Ok("made by buffer", five != Entity.Null && m.GetBuffer<Way>(five)[0].At.x == 3);
        var ps = 0; foreach (var e in m.CreateEntityQuery(typeof(Parent)).ToEntityArray(Allocator.Temp)) if (m.GetComponentData<Parent>(e).Value == five) { ps++; m.DestroyEntity(e); } Ok("reference patched", ps == 1); m.DestroyEntity(five);
        // many
        var arch = m.CreateArchetype(typeof(LocalTransform), typeof(LocalToWorld), typeof(Health)); var many = m.CreateEntity(arch, 1000, Allocator.Temp); for (int i = 0; i < many.Length; i++) m.SetComponentData(many[i], new Health { Value = 5 + i % 20 }); var hq = m.CreateEntityQuery(typeof(Health), typeof(LocalToWorld)); Ok("chunks", hq.CalculateChunkCount() == 8); var arr = hq.ToComponentDataArray<Health>(Allocator.Temp); int sum = 0; foreach (var h in arr) sum += h.Value; Ok("sum " + sum, sum == 1000 * 5 + 50 * 190);
        m.DestroyEntity(many[0]); m.DestroyEntity(many[500]); Ok("holes", hq.CalculateEntityCount() == 998 && m.GetComponentData<Health>(many[999]).Value == 5 + 999 % 20 && m.Exists(many[1]));
        // blobs
        BlobAssetReference<Tree> r; using (var bl = new BlobBuilder(Allocator.Temp)) { ref var root = ref bl.ConstructRoot<Tree>(); var nums = bl.Allocate(ref root.Nums, 5); for (int i = 0; i < 5; i++) nums[i] = i * i; ref var one = ref bl.Allocate(ref root.One); one = 7.5f; bl.AllocateString(ref root.Name, "شجرة"); r = bl.CreateBlobAssetReference<Tree>(Allocator.Persistent); } Ok("blob", r.Value.Nums.Length == 5 && r.Value.Nums[4] == 16 && r.Value.One.Value == 7.5f && r.Value.Name.ToString() == "شجرة"); r.Dispose();
        // parents
        var up = m.CreateEntity(typeof(LocalTransform), typeof(LocalToWorld)); m.SetComponentData(up, LocalTransform.FromPosition(10, 0, 0)); var kid = m.CreateEntity(typeof(LocalTransform), typeof(LocalToWorld), typeof(Parent)); m.SetComponentData(kid, LocalTransform.FromPosition(0, 2, 0)); m.SetComponentData(kid, new Parent { Value = up }); m.SetName(kid, "kid"); m.SetName(up, "up");
        try { m.GetComponentData<Dead>(a); m.GetComponentData<Spawner>(a); Ok("missing throws", false); } catch (System.ArgumentException) { }
        return n;
    }
    public static string Second()
    {
        var w = World.DefaultGameObjectInjectionWorld; var m = w.EntityManager; Entity kid = default, up = default; foreach (var e in m.GetAllEntities()) { if (m.GetName(e) == "kid") kid = e; if (m.GetName(e) == "up") up = e; }
        Ok("child list", m.GetBuffer<Child>(up).Length == 1); Ok("child place " + m.GetComponentData<LocalToWorld>(kid).Position, math.all(m.GetComponentData<LocalToWorld>(kid).Position == new float3(10, 2, 0))); m.DestroyEntity(up); return "";
    }
    public static string Third() { var m = World.DefaultGameObjectInjectionWorld.EntityManager; foreach (var e in m.GetAllEntities()) if (m.GetName(e) == "kid") { Ok("parent gone", !m.HasComponent<Parent>(e) && m.GetComponentData<LocalToWorld>(e).Position.y == 2 && m.GetComponentData<LocalToWorld>(e).Position.x == 0); return ""; } Ok("kid alive", false); return ""; }
}
""";
var svc = new ScriptService(false); svc.Update("Game.cs", code); var (dll, pdb, problems) = svc.Build(); foreach (var p in problems.Where(p => p.IsError)) Console.WriteLine($"{p.Line}:{p.Column} {p.Message}"); if (dll == null) return 1;
var asm = ScriptService.Load(dll, pdb); Types.SetUser(asm.GetTypes()); Type G(string t) => asm.GetType(t); int errors = 0; Debug.logReceived += (m, s, t) => { if (t is LogType.Error or LogType.Exception) { errors++; Console.WriteLine("LOG " + m + "\n" + s); } };
object St(string t, string f) => G(t).GetField(f).GetValue(null); void Set(string t, string f, object v) => G(t).GetField(f).SetValue(null, v); object Call(string f) => G("T").GetMethod(f).Invoke(null, null); void Tick(int k) { for (int i = 0; i < k; i++) Runtime.Tick(1 / 60f); }

SceneManager.Open(new Scene { name = "One" }); var sub = new GameObject("sub").AddComponent<SubScene>(); var pre = GameObject.CreatePrimitive(PrimitiveType.Cube); pre.name = "cube"; pre.AddComponent(G("RotationSpeedAuthoring")); var leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere); leaf.transform.SetParent(pre.transform, false); leaf.transform.localPosition = new Vector3(0, 0, 2); typeof(GameObject).GetField("persistent", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pre, true); pre.gameObject.SetActive(true);
var place = new GameObject("spawner"); place.transform.position = new Vector3(1, 2, 3); place.transform.SetParent(sub.transform, true); var au = place.AddComponent(G("SpawnerAuthoring")); G("SpawnerAuthoring").GetField("Prefab").SetValue(au, pre); G("SpawnerAuthoring").GetField("SpawnRate").SetValue(au, .1f);
Runtime.Play(); var w = Unity.Entities.World.DefaultGameObjectInjectionWorld; Ok("a world was made", w != null); Tick(1);
var m = w.EntityManager; var all = m.CreateEntityQuery(new EntityQueryDesc { All = [typeof(LocalTransform)] }); Ok("spawned one", all.CalculateEntityCount() == 2, all.CalculateEntityCount()); Tick(30); int made = all.CalculateEntityCount() / 2; Ok("spawns by the clock", made is >= 5 and <= 7, made);
var one = m.CreateEntityQuery(typeof(LocalTransform), ComponentType.Exclude<Parent>()).ToEntityArray(Allocator.Temp)[0]; var tm = m.GetComponentData<LocalTransform>(one); Ok("placed", math.all(tm.Position == new float3(1, 2, 3)), tm.Position); Ok("turned", math.abs(tm.Rotation.value.y) > .1f, tm.Rotation); int leaves = 0, right = 0; foreach (var e in m.CreateEntityQuery(typeof(Parent)).ToEntityArray(Allocator.Temp)) { leaves++; var p = m.GetComponentData<Parent>(e).Value; if (m.Exists(p) && !m.HasComponent<Unity.Entities.Prefab>(p) && math.abs(math.distance(m.GetComponentData<LocalToWorld>(e).Position, m.GetComponentData<LocalToWorld>(p).Position) - 2) < .001f) right++; } Ok("children of copies follow their own parent", leaves == made && right == made, $"{right}/{leaves}");
Ok("system order", ((string)St("ScoreSystem", "Order")).StartsWith("FSAFSA"), St("ScoreSystem", "Order")); Ok("fixed steps", (int)St("StepSystem", "Steps") is >= 29 and <= 32 && math.abs((float)St("StepSystem", "Dt") - 1 / 60f) < 1e-5f, St("StepSystem", "Steps"));
Call("All"); foreach (string s in (List<string>)St("T", "Bad")) Ok(s, false); ((List<string>)St("T", "Bad")).Clear(); Tick(1); Call("Second"); Tick(1); Call("Third"); foreach (string s in (List<string>)St("T", "Bad")) Ok(s, false);
Set("HurtSystem", "Go", true); Tick(2); Ok("dead counted", (int)St("HurtSystem", "Dead") > 200, St("HurtSystem", "Dead")); int d = (int)St("HurtSystem", "Dead"); Ok("index in query", (int)St("HurtSystem", "Index") == d * (d - 1) / 2, St("HurtSystem", "Index")); Tick(3); Set("HurtSystem", "Go", false); Tick(1); var hq = m.CreateEntityQuery(ComponentType.ReadOnly(G("Health"))); Ok("everyone dead", hq.CalculateEntityCount() == 0, hq.CalculateEntityCount());
Set("WalkSystem", "Go", true); Tick(1); Ok("aspects", (int)St("WalkSystem", "Seen") == all.CalculateEntityCount() / 2 - 0 || (int)St("WalkSystem", "Seen") > 0, St("WalkSystem", "Seen")); var box = Assembly.GetAssembly(typeof(Runtime)); Tick(1);
var sw = System.Diagnostics.Stopwatch.StartNew(); var arc = m.CreateArchetype(typeof(LocalTransform), typeof(LocalToWorld), G("RotationSpeed")); m.CreateEntity(arc, 50000); Set("WalkSystem", "Go", false); Tick(3); sw.Restart(); Tick(10); Console.WriteLine($"50,000 turning entities: {sw.Elapsed.TotalMilliseconds / 10:0.0} ms a frame");
Runtime.Stop(); Ok("world gone", Unity.Entities.World.DefaultGameObjectInjectionWorld == null && Unity.Entities.World.All.Count == 0); Runtime.Play(); Tick(3); Ok("plays again", Unity.Entities.World.DefaultGameObjectInjectionWorld != null); Runtime.Stop(); Ok("no errors", errors == 0, errors);
Console.WriteLine(bad == 0 ? $"ALL OK ({n})" : $"{bad} FAILED of {n}"); return bad;
