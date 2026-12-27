using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Unity.Collections;

[AttributeUsage(AttributeTargets.All)]
public sealed class ReadOnlyAttribute : Attribute
{
}

public enum Allocator
{
    Invalid,
    None,
    Temp,
    TempJob,
    Persistent
}

public struct NativeHashMap<K, V>(int cap, Allocator a) : IDisposable where K : struct, IEquatable<K> where V : struct
{
    private ConcurrentDictionary<K, V> d = new ConcurrentDictionary<K, V>();

    public readonly int Count => d.Count;

    public readonly bool IsCreated => d != null;

    public readonly V this[K k]
    {
        get
        {
            return d[k];
        }
        set
        {
            d[k] = value;
        }
    }

    public readonly bool TryAdd(K k, V v)
    {
        return d.TryAdd(k, v);
    }

    public readonly void Add(K k, V v)
    {
        if (!d.TryAdd(k, v))
        {
            throw new ArgumentException($"An item with the same key has already been added: {k}");
        }
    }

    public readonly bool TryGetValue(K k, out V v)
    {
        return d.TryGetValue(k, out v);
    }

    public readonly bool ContainsKey(K k)
    {
        return d.ContainsKey(k);
    }

    public readonly bool Remove(K k)
    {
        V value;
        return d.TryRemove(k, out value);
    }

    public readonly void Clear()
    {
        d.Clear();
    }

    public void Dispose()
    {
        d = null;
    }
}

[AttributeUsage(AttributeTargets.All)]
public sealed class WriteOnlyAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.All)]
public sealed class DeallocateOnJobCompletionAttribute : Attribute
{
}

public partial struct NativeArray<T> : IDisposable, IEnumerable<T>, IEnumerable where T : struct
{
    internal T[] a;

    internal int at;

    internal int n;

    public readonly int Length => n;

    public readonly bool IsCreated => a != null;

    public readonly T this[int i]
    {
        get
        {
            if ((uint)i >= (uint)n)
            {
                throw new IndexOutOfRangeException($"Index {i} is out of range of '{n}' Length.");
            }
            return a[at + i];
        }
        set
        {
            if ((uint)i >= (uint)n)
            {
                throw new IndexOutOfRangeException($"Index {i} is out of range of '{n}' Length.");
            }
            a[at + i] = value;
        }
    }

    public NativeArray(int length, Allocator al, NativeArrayOptions o = NativeArrayOptions.ClearMemory)
    {
        a = new T[length];
        at = 0;
        n = length;
    }

    public NativeArray(T[] from, Allocator al)
    {
        a = (T[])from.Clone();
        at = 0;
        n = a.Length;
    }

    public NativeArray(NativeArray<T> from, Allocator al)
    {
        a = from.ToArray();
        at = 0;
        n = a.Length;
    }

    public void Dispose()
    {
        a = null;
        n = 0;
    }

    public readonly T[] ToArray()
    {
        return a.AsSpan(at, n).ToArray();
    }

    public readonly void CopyTo(T[] t)
    {
        a.AsSpan(at, n).CopyTo(t);
    }

    public readonly void CopyTo(NativeArray<T> t)
    {
        a.AsSpan(at, n).CopyTo(t.AsSpan());
    }

    public readonly void CopyFrom(T[] f)
    {
        f.CopyTo(a, at);
    }

    public readonly void CopyFrom(NativeArray<T> f)
    {
        f.AsSpan().CopyTo(a.AsSpan(at, n));
    }

    public readonly Span<T> AsSpan()
    {
        return a.AsSpan(at, n);
    }

    public readonly NativeArray<T> GetSubArray(int s, int c)
    {
        return new NativeArray<T>
        {
            a = a,
            at = at + s,
            n = c
        };
    }

    public static void Copy(NativeArray<T> f, NativeArray<T> t)
    {
        f.CopyTo(t);
    }

    public readonly IEnumerator<T> GetEnumerator()
    {
        for (int i = 0; i < n; i++)
        {
            yield return a[at + i];
        }
    }

    readonly IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}

public struct NativeList<T> : IDisposable, IEnumerable<T>, IEnumerable where T : struct
{
    private List<T> l;

    public readonly int Length => l.Count;

    public readonly bool IsCreated => l != null;

    public readonly bool IsEmpty => l.Count == 0;

    public readonly int Capacity
    {
        get
        {
            return l.Capacity;
        }
        set
        {
            l.Capacity = value;
        }
    }

    public readonly T this[int i]
    {
        get
        {
            return l[i];
        }
        set
        {
            l[i] = value;
        }
    }

    public NativeList(Allocator a)
    {
        l = new List<T>();
    }

    public NativeList(int cap, Allocator a)
    {
        l = new List<T>(cap);
    }

    public readonly void Add(T v)
    {
        l.Add(v);
    }

    public readonly void AddRange(NativeArray<T> v)
    {
        l.AddRange(v);
    }

    public readonly void RemoveAt(int i)
    {
        l.RemoveAt(i);
    }

    public readonly void RemoveAtSwapBack(int i)
    {
        List<T> list = l;
        List<T> list2 = l;
        list[i] = list2[list2.Count - 1];
        l.RemoveAt(l.Count - 1);
    }

    public readonly void Clear()
    {
        l.Clear();
    }

    public readonly NativeArray<T> ToArray(Allocator a)
    {
        return new NativeArray<T>(l.ToArray(), a);
    }

    public readonly NativeArray<T> AsArray()
    {
        return new NativeArray<T>(l.ToArray(), Allocator.Temp);
    }

    public void Dispose()
    {
        l = null;
    }

    public readonly IEnumerator<T> GetEnumerator()
    {
        return l.GetEnumerator();
    }

    readonly IEnumerator IEnumerable.GetEnumerator()
    {
        return l.GetEnumerator();
    }
}

public struct NativeQueue<T>(Allocator a) : IDisposable where T : struct
{
    private ConcurrentQueue<T> q = new ConcurrentQueue<T>();

    public readonly int Count => q.Count;

    public readonly bool IsCreated => q != null;

    public readonly void Enqueue(T v)
    {
        q.Enqueue(v);
    }

    public readonly T Dequeue()
    {
        if (!q.TryDequeue(out var result))
        {
            throw new InvalidOperationException("Trying to dequeue from an empty queue.");
        }
        return result;
    }

    public readonly bool TryDequeue(out T v)
    {
        return q.TryDequeue(out v);
    }

    public readonly void Clear()
    {
        q.Clear();
    }

    public void Dispose()
    {
        q = null;
    }
}

public enum NativeArrayOptions
{
    UninitializedMemory,
    ClearMemory
}
