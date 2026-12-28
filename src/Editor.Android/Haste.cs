using Android.Content; using Android.OS; using System;
/// Tells Android how long each picture took and how long it may take, so that the phone raises the speed of its chips when a game needs it
/// instead of saving power while pictures come late. Phones that don't know this simply go on as before.
sealed class Haste(Context app) { PerformanceHintManager.Session session; int thread; long aim; bool off; double sum; int n;
    /// Times in thousandths of a second. The chip's time is 0 when it is not known.
    public void Tell(double cpu, double gpu, double allowed) { if (off || !OperatingSystem.IsAndroidVersionAtLeast(31) || cpu + gpu <= 0) return; try {
            int t = Process.MyTid(); long want = Math.Max(1_000_000, (long)(allowed * .9e6)); if (session == null || t != thread) { Stop(); var m = (PerformanceHintManager)app.GetSystemService(Context.PerformanceHintService); session = m?.CreateHintSession([t], want); if (session == null) { off = true; return; } (thread, aim) = (t, want); }
            if (Math.Abs(want - aim) > 200_000) session.UpdateTargetWorkDuration(aim = want); long all = Math.Max(1, (long)(Math.Max(cpu, gpu) * 1e6));
            if (OperatingSystem.IsAndroidVersionAtLeast(35)) { using var w = new WorkDuration(); w.WorkPeriodStartTimestampNanos = Math.Max(1, Java.Lang.JavaSystem.NanoTime() - all); w.ActualTotalDurationNanos = all; w.ActualCpuDurationNanos = Math.Max(1, (long)(cpu * 1e6)); w.ActualGpuDurationNanos = Math.Max(0, (long)(gpu * 1e6)); session.ReportActualWorkDuration(w); } else session.ReportActualWorkDuration(all); }
        catch (Exception e) when (e is not OutOfMemoryException) { off = true; Stop(); } }
    public void Stop() { try { session?.Close(); } catch (Exception) { } session = null; } }
