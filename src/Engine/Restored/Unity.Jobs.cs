using Star3D;
using System;
using System.Linq;
using System.Threading.Tasks;
using Unity.Collections;

namespace Unity.Jobs;

public interface IJobFor
{
    void Execute(int index);
}

public static class JobExtensions
{
    public static JobHandle Schedule<J>(this J j, JobHandle after = default(JobHandle)) where J : struct, IJob
    {
        return JobHandle.Go(() =>
        {
            j.Execute();
        }, after);
    }

    public static void Run<J>(this J j) where J : struct, IJob
    {
        j.Execute();
    }

    private static void All<J>(J j, int n, int batch, Action<J, int> f)
    {
        batch = Math.Max(1, batch);
        Parallel.For(0, (n + batch - 1) / batch, (int b) =>
        {
            J arg = j;
            int i = b * batch;
            for (int num = Math.Min(n, i + batch); i < num; i++)
            {
                f(arg, i);
            }
        });
    }

    public static JobHandle Schedule<J>(this J j, int length, int batch, JobHandle after = default(JobHandle)) where J : struct, IJobParallelFor
    {
        return JobHandle.Go(() =>
        {
            All(j, length, batch, (J c, int i) =>
            {
                c.Execute(i);
            });
        }, after);
    }

    public static void Run<J>(this J j, int length) where J : struct, IJobParallelFor
    {
        for (int i = 0; i < length; i++)
        {
            j.Execute(i);
        }
    }
}

public static class JobForExtensions
{
    public static JobHandle Schedule<J>(this J j, int length, JobHandle after) where J : struct, IJobFor
    {
        return JobHandle.Go(() =>
        {
            for (int i = 0; i < length; i++)
            {
                j.Execute(i);
            }
        }, after);
    }

    public static JobHandle ScheduleParallel<J>(this J j, int length, int batch, JobHandle after) where J : struct, IJobFor
    {
        return JobHandle.Go(() =>
        {
            Parallel.For(0, length, (int i) =>
            {
                j.Execute(i);
            });
        }, after);
    }

    public static void Run<J>(this J j, int length) where J : struct, IJobFor
    {
        for (int i = 0; i < length; i++)
        {
            j.Execute(i);
        }
    }
}

public partial struct JobHandle
{
    internal Task t;

    public readonly bool IsCompleted
    {
        get
        {
            if (t != null)
            {
                return t.IsCompleted;
            }
            return true;
        }
    }

    public readonly void Complete()
    {
        try
        {
            t?.Wait();
        }
        catch (AggregateException ex)
        {
            Debug.LogException(ex.InnerException ?? ex);
        }
    }

    public static void ScheduleBatchedJobs()
    {
    }

    public static void CompleteAll(NativeArray<JobHandle> l)
    {
        foreach (JobHandle item in l)
        {
            item.Complete();
        }
    }

    public static JobHandle CombineDependencies(JobHandle a, JobHandle b)
    {
        return CombineDependencies(new JobHandle[2] { a, b });
    }

    public static JobHandle CombineDependencies(JobHandle a, JobHandle b, JobHandle c)
    {
        return CombineDependencies(new JobHandle[3] { a, b, c });
    }

    private static JobHandle CombineDependencies(JobHandle[] l)
    {
        return new JobHandle
        {
            t = Task.WhenAll(from x in l
                where x.t != null
                select x.t)
        };
    }

    public static JobHandle CombineDependencies(NativeArray<JobHandle> l)
    {
        return CombineDependencies(l.ToArray());
    }

    internal static JobHandle Go(Action a, JobHandle after)
    {
        return new JobHandle
        {
            t = ((after.t == null || after.t.IsCompletedSuccessfully) ? Task.Run(a) : after.t.ContinueWith((Task x) =>
            {
                if (x.IsFaulted)
                {
                    throw x.Exception.InnerException;
                }
                a();
            }))
        };
    }
}

public interface IJobParallelFor
{
    void Execute(int index);
}

public interface IJob
{
    void Execute();
}
