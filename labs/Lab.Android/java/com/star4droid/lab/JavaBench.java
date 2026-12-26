package com.star4droid.lab;
import com.badlogic.gdx.math.*; import com.badlogic.gdx.physics.bullet.Bullet; import com.badlogic.gdx.physics.bullet.collision.*; import com.badlogic.gdx.physics.bullet.dynamics.*; import java.util.*;
import physxandroid.*; import physxandroid.common.*; import physxandroid.geometry.*; import physxandroid.physics.*; import physxandroid.extensions.*;
public class JavaBench {
    static final class V { float x, y, z; V(float a, float b, float c) { x = a; y = b; z = c; } V add(V o) { return new V(x + o.x, y + o.y, z + o.z); } V mul(float f) { return new V(x * f, y * f, z * f); } }
    static float spin(int n) { V p = new V(0, 0, 0), up = new V(0, 1, 0); for (int i = 0; i < n; i++) p = p.add(new V(1, i & 3, 0).mul(.5f).add(up).mul(.016f)); return p.x; }
    public static double math() { double best = 1e9; for (int r = 0; r < 6; r++) { long t = System.nanoTime(); if (spin(20000000) < 0) return -1; best = Math.min(best, (System.nanoTime() - t) / 1e6); } return best; }
    public static double bullet(int n) {
        Bullet.init(); btDefaultCollisionConfiguration c = new btDefaultCollisionConfiguration(); btCollisionDispatcher d = new btCollisionDispatcher(c); btDbvtBroadphase b = new btDbvtBroadphase(); btSequentialImpulseConstraintSolver s = new btSequentialImpulseConstraintSolver(); btDiscreteDynamicsWorld w = new btDiscreteDynamicsWorld(d, b, s, c); w.setGravity(new Vector3(0, -9.81f, 0));
        List<Object> keep = new ArrayList<>(); btBoxShape g = new btBoxShape(new Vector3(100, 1, 100)), bs = new btBoxShape(new Vector3(.5f, .5f, .5f)); btRigidBody gb = new btRigidBody(0, null, g); gb.setWorldTransform(new Matrix4().setToTranslation(0, -1, 0)); w.addRigidBody(gb); Vector3 in = new Vector3(); bs.calculateLocalInertia(1, in);
        for (int i = 0; i < n; i++) { btRigidBody r = new btRigidBody(1, null, bs, in); r.setWorldTransform(new Matrix4().setToTranslation((i % 10) * 1.05f, 0.6f + (i / 100) * 1.05f, ((i / 10) % 10) * 1.05f + (i % 7) * 0.01f)); r.setActivationState(4); w.addRigidBody(r); keep.add(r); }
        for (int i = 0; i < 60; i++) w.stepSimulation(1 / 60f, 0); long t = System.nanoTime(); for (int i = 0; i < 240; i++) w.stepSimulation(1 / 60f, 0); double ms = (System.nanoTime() - t) / 1e6 / 240;
        for (Object o : keep) { w.removeRigidBody((btRigidBody) o); ((btRigidBody) o).dispose(); } w.removeRigidBody(gb); gb.dispose(); w.dispose(); s.dispose(); b.dispose(); d.dispose(); c.dispose(); g.dispose(); bs.dispose(); return ms;
    }
    static PxPhysics p; static PxTolerancesScale ts;
    public static double physx(int n, int threads) {
        if (p == null) { int v = PxTopLevelFunctions.getPHYSICS_VERSION(); PxFoundation f = PxTopLevelFunctions.CreateFoundation(v, new PxDefaultAllocator(), new PxDefaultErrorCallback()); ts = new PxTolerancesScale(); p = PxTopLevelFunctions.CreatePhysics(v, f, ts); }
        PxSceneDesc sd = new PxSceneDesc(ts); sd.setGravity(new PxVec3(0, -9.81f, 0)); sd.setCpuDispatcher(PxTopLevelFunctions.DefaultCpuDispatcherCreate(threads)); sd.setFilterShader(PxTopLevelFunctions.DefaultFilterShader()); PxScene s = p.createScene(sd);
        PxMaterial m = p.createMaterial(.5f, .5f, 0); PxShapeFlags sf = new PxShapeFlags((byte) (PxShapeFlagEnum.eSCENE_QUERY_SHAPE.value | PxShapeFlagEnum.eSIMULATION_SHAPE.value)); PxFilterData fd = new PxFilterData(1, 1, 0, 0);
        PxShape gs = p.createShape(new PxBoxGeometry(100, 1, 100), m, true, sf); gs.setSimulationFilterData(fd); PxRigidStatic g = p.createRigidStatic(new PxTransform(new PxVec3(0, -1, 0), new PxQuat(0, 0, 0, 1))); g.attachShape(gs); s.addActor(g); PxShape bs = p.createShape(new PxBoxGeometry(.5f, .5f, .5f), m, false, sf); bs.setSimulationFilterData(fd);
        for (int i = 0; i < n; i++) { PxRigidDynamic r = p.createRigidDynamic(new PxTransform(new PxVec3((i % 10) * 1.05f, 0.6f + (i / 100) * 1.05f, ((i / 10) % 10) * 1.05f + (i % 7) * 0.01f), new PxQuat(0, 0, 0, 1))); r.attachShape(bs); PxRigidBodyExt.setMassAndUpdateInertia(r, 1f); r.setSleepThreshold(0); s.addActor(r); }
        for (int i = 0; i < 60; i++) { s.simulate(1 / 60f); s.fetchResults(true); } long t = System.nanoTime(); for (int i = 0; i < 240; i++) { s.simulate(1 / 60f); s.fetchResults(true); } double ms = (System.nanoTime() - t) / 1e6 / 240; s.release(); return ms;
    }
}
