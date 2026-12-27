using System.Runtime.InteropServices;
namespace Star3D;
/// The C functions of native/physics.cpp.
static unsafe class Px {
    const string D = "star3dphys";
    [StructLayout(LayoutKind.Sequential)] internal struct Contact { public ulong a, b; public int kind, first, count; public Vector3 impulse, relative; }
    [StructLayout(LayoutKind.Sequential)] internal struct Point { public Vector3 p, n; public float sep; public Vector3 impulse; }
    [StructLayout(LayoutKind.Sequential)] internal struct Trigger { public ulong a, b; public int kind; }
    [StructLayout(LayoutKind.Sequential)] internal struct Moved { public ulong id; public Vector3 p; public Quaternion q; }
    [StructLayout(LayoutKind.Sequential)] internal struct Hit { public ulong id; public Vector3 p, n; public float d; public int face; public float u, v; }
    [StructLayout(LayoutKind.Sequential)] internal struct Body { public float mass, drag, angularDrag, maxAngular, maxDepen, sleep; public int kinematic, gravity, ccd, locks, iterations, velIterations, autoCom, autoInertia; public Vector3 com, inertia; public Quaternion inertiaRot; }
    [StructLayout(LayoutKind.Sequential)] internal struct Lim { public float value, bounce, contact, spring, damper; }
    [StructLayout(LayoutKind.Sequential)] internal struct Drv { public float spring, damper, force; public int accel; }
    [StructLayout(LayoutKind.Sequential)] internal struct Six { public fixed int motion[6]; public Lim linear, twistLo, twistHi, swingY, swingZ; public Drv x, y, z, swing, twist, slerp; public Vector3 target; public Quaternion targetRot; public Vector3 velocity, angular; public int project; public float projDist, projAngle; }
    [StructLayout(LayoutKind.Sequential)] internal struct CHit { public ulong id; public Vector3 p, n, dir; public float len; }
    [DllImport(D)] internal static extern int px_init(int threads);
    [DllImport(D)] internal static extern byte* px_error(out int count);
    [DllImport(D)] internal static extern void px_close();
    [DllImport(D)] internal static extern void px_open(in Vector3 g, float bounce);
    [DllImport(D)] internal static extern void px_gravity(in Vector3 g);
    [DllImport(D)] internal static extern void px_layers(uint* m);
    [DllImport(D)] internal static extern void px_step(float dt);
    [DllImport(D)] internal static extern int px_contacts(out Contact* c, out Point* p);
    [DllImport(D)] internal static extern int px_triggers(out Trigger* t);
    [DllImport(D)] internal static extern int px_broken(out ulong* b);
    [DllImport(D)] internal static extern int px_moved(out Moved* m);
    [DllImport(D)] internal static extern nint px_material(float s, float d, float b, int fc, int bc);
    [DllImport(D)] internal static extern void px_material_set(nint m, float s, float d, float b, int fc, int bc);
    [DllImport(D)] internal static extern nint px_actor(int dynamic, in Vector3 p, in Quaternion q, ulong id);
    [DllImport(D)] internal static extern void px_release(nint a);
    [DllImport(D)] internal static extern void px_pose(nint a, out Vector3 p, out Quaternion q);
    [DllImport(D)] internal static extern void px_set_pose(nint a, in Vector3 p, in Quaternion q, int wake);
    [DllImport(D)] internal static extern void px_target(nint a, in Vector3 p, in Quaternion q);
    [DllImport(D)] internal static extern nint px_mesh(Vector3* v, int nv, int* t, int nt);
    [DllImport(D)] internal static extern nint px_convex(Vector3* v, int nv);
    [DllImport(D)] internal static extern void px_mesh_free(nint m);
    [DllImport(D)] internal static extern nint px_field(int* s, int rows, int cols);
    [DllImport(D)] internal static extern nint px_shape(nint a, int kind, in Vector3 size, nint mesh, in Vector3 p, in Quaternion q, nint m, int bits, int layer, float offset, ulong id);
    [DllImport(D)] internal static extern void px_shape_free(nint a, nint s);
    [DllImport(D)] internal static extern int px_shape_geo(nint s, int kind, in Vector3 size, nint mesh, in Vector3 p, in Quaternion q);
    [DllImport(D)] internal static extern void px_shape_set(nint s, nint m, int bits, int layer, float offset);
    [DllImport(D)] internal static extern void px_refilter(nint a);
    [DllImport(D)] internal static extern void px_ignore(ulong a, ulong b, int on);
    [DllImport(D)] internal static extern int px_ignored(ulong a, ulong b);
    [DllImport(D)] internal static extern void px_body(nint a, in Body b);
    [DllImport(D)] internal static extern void px_mass(nint a, in Body b);
    [DllImport(D)] internal static extern void px_mass_get(nint a, out Vector3 com, out Vector3 inertia, out Quaternion rot);
    [DllImport(D)] internal static extern void px_velocity(nint a, out Vector3 l, out Vector3 w);
    [DllImport(D)] internal static extern void px_set_velocity(nint a, in Vector3 v);
    [DllImport(D)] internal static extern void px_set_angular(nint a, in Vector3 v);
    [DllImport(D)] internal static extern void px_force(nint a, in Vector3 f, int mode);
    [DllImport(D)] internal static extern void px_torque(nint a, in Vector3 f, int mode);
    [DllImport(D)] internal static extern void px_force_at(nint a, in Vector3 f, in Vector3 p, int mode);
    [DllImport(D)] internal static extern void px_sleep(nint a, int on);
    [DllImport(D)] internal static extern int px_sleeping(nint a);
    [DllImport(D)] internal static extern int px_raycast(in Vector3 o, in Vector3 d, float dist, uint mask, int trig, Hit* hits, int max, nint skip);
    [DllImport(D)] internal static extern int px_sweep(int kind, in Vector3 size, in Vector3 o, in Quaternion r, in Vector3 d, float dist, uint mask, int trig, Hit* hits, int max, nint skip);
    [DllImport(D)] internal static extern int px_overlap(int kind, in Vector3 size, in Vector3 o, in Quaternion r, uint mask, int trig, ulong* ids, int max);
    [DllImport(D)] internal static extern int px_shape_ray(nint a, nint s, in Vector3 o, in Vector3 d, float dist, out Hit hit);
    [DllImport(D)] internal static extern float px_closest(nint a, nint s, in Vector3 p, out Vector3 r);
    [DllImport(D)] internal static extern int px_penetration(nint a, in Vector3 pa, in Quaternion qa, nint b, in Vector3 pb, in Quaternion qb, out Vector3 dir, out float depth);
    [DllImport(D)] internal static extern void px_bounds(nint a, nint s, out Vector3 lo, out Vector3 hi);
    [DllImport(D)] internal static extern nint px_joint(int kind, nint a, in Vector3 pa, in Quaternion qa, nint b, in Vector3 pb, in Quaternion qb, ulong id);
    [DllImport(D)] internal static extern void px_joint_free(nint j);
    [DllImport(D)] internal static extern void px_joint_set(nint j, float force, float torque, int collide, int preprocess, float mass, float other);
    [DllImport(D)] internal static extern void px_joint_frame(nint j, in Vector3 pa, in Quaternion qa, in Vector3 pb, in Quaternion qb);
    [DllImport(D)] internal static extern void px_joint_force(nint j, out Vector3 f, out Vector3 t);
    [DllImport(D)] internal static extern void px_hinge(nint j, int limit, float lo, float hi, float bounce, float bounceMin, float contact, int spring, float k, float damp, float target, int motor, float speed, float force, int free);
    [DllImport(D)] internal static extern float px_hinge_angle(nint j);
    [DllImport(D)] internal static extern float px_hinge_speed(nint j);
    [DllImport(D)] internal static extern void px_distance(nint j, float lo, float hi, float tol, float k, float damp);
    [DllImport(D)] internal static extern void px_six(nint j, in Six s);
    [DllImport(D)] internal static extern nint px_ctrl(in Vector3 p, float r, float h, float slope, float step, float skin, nint m, ulong body, ulong shape, int layer);
    [DllImport(D)] internal static extern void px_ctrl_free(nint c);
    [DllImport(D)] internal static extern nint px_ctrl_actor(nint c);
    [DllImport(D)] internal static extern nint px_ctrl_shape(nint c);
    [DllImport(D)] internal static extern int px_ctrl_move(nint c, in Vector3 d, float dt, float min, int layer, out Vector3 pos, out CHit* hits, out int n);
    [DllImport(D)] internal static extern void px_ctrl_pose(nint c, in Vector3 p);
    [DllImport(D)] internal static extern void px_ctrl_set(nint c, float r, float h, float slope, float step, float skin, int layer);

    [DllImport("star3dphys")]
    internal static extern nint px_art();

    [DllImport("star3dphys")]
    internal static extern void px_art_set(nint a, int stay, int iters, int velIters, float sleep);

    [DllImport("star3dphys")]
    internal static extern void px_art_enter(nint a);

    [DllImport("star3dphys")]
    internal static extern void px_art_free(nint a);

    [DllImport("star3dphys")]
    internal static extern nint px_link(nint a, nint parent, in Vector3 p, in Quaternion q, ulong id);

    [DllImport("star3dphys")]
    internal static extern void px_link_set(nint l, in Body b);

    [DllImport("star3dphys")]
    internal static extern void px_ajoint(nint l, int type, in Vector3 pp, in Quaternion pq, in Vector3 cp, in Quaternion cq, float friction, float maxV);

    [DllImport("star3dphys")]
    internal static extern void px_axis(nint l, int axis, int motion, float lo, float hi, float k, float damp, float force, int accel, float target, float speed);

    [DllImport("star3dphys")]
    internal unsafe static extern int px_dof_get(nint a, nint l, int what, float* @out);

    [DllImport("star3dphys")]
    internal unsafe static extern void px_dof_set(nint a, nint l, int what, float* v, int add);

    [DllImport("star3dphys")]
    internal static extern void px_art_root(nint a, in Vector3 p, in Quaternion q);

    [DllImport("star3dphys")]
    internal static extern void px_art_speed(nint a, in Vector3 v, in Vector3 w);

    [DllImport("star3dphys")]
    internal static extern void px_art_sleep(nint a, int on);

    [DllImport("star3dphys")]
    internal static extern int px_art_sleeping(nint a);

    [DllImport("star3dphys")]
    internal static extern void px_shape_masks(nint s, uint ex, uint inc, int priority);
}
