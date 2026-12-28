using System;
using System.Collections;
using System.Threading.Tasks;

namespace Star3D.ResourceManagement.AsyncOperations;

public enum AsyncOperationStatus
{
    None,
    Succeeded,
    Failed
}

public partial struct AsyncOperationHandle<T> : IEnumerator
{
    internal Op<T> o;

    public readonly T Result => o.Result;

    public readonly AsyncOperationStatus Status => o?.Status ?? AsyncOperationStatus.None;

    public readonly bool IsDone => o?.isDone ?? true;

    public readonly float PercentComplete => IsDone ? 1 : o?.progress ?? 0;

    public readonly Exception OperationException => o.Error;

    public readonly Task<T> Task => o.t.Task;

    readonly object IEnumerator.Current => null;

    public readonly event Action<AsyncOperationHandle<T>> Completed
    {
        add
        {
            AsyncOperationHandle<T> h = this;
            o.completed += (AsyncOperation _) =>
            {
                value(h);
            };
        }
        remove
        {
        }
    }

    internal AsyncOperationHandle(Op<T> o)
    {
        this.o = o;
        Op<T> me = o;
        o.completed += (AsyncOperation _) =>
        {
            if (me.Error != null)
            {
                me.t.TrySetResult(default);
            }
            else
            {
                me.t.TrySetResult(me.Result);
            }
        };
    }

    public readonly bool IsValid()
    {
        return o != null;
    }

    public readonly T WaitForCompletion()
    {
        Host.RunLater();
        return o.Result;
    }

    readonly bool IEnumerator.MoveNext()
    {
        return !IsDone;
    }

    readonly void IEnumerator.Reset()
    {
    }
}

public sealed partial class Op<T> : AsyncOperation, IOp
{
    public T Result;

    public AsyncOperationStatus Status;

    public Exception Error;

    internal readonly TaskCompletionSource<T> t = new TaskCompletionSource<T>();
}
