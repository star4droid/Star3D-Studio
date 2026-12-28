using System;
using System.Collections.Generic;

namespace Star3D.Pool;

public static class GenericPool<T> where T : class, new()
{
    private static readonly ObjectPool<T> p = new ObjectPool<T>(() => new T());

    public static T Get()
    {
        return p.Get();
    }

    public static PooledObject<T> Get(out T value)
    {
        return p.Get(out value);
    }

    public static void Release(T toRelease)
    {
        p.Release(toRelease);
    }
}

public class CollectionPool<C, T> where C : class, ICollection<T>, new()
{
    private static readonly ObjectPool<C> p = new ObjectPool<C>(() => new C(), null, (C c) =>
    {
        c.Clear();
    });

    public static C Get()
    {
        return p.Get();
    }

    public static PooledObject<C> Get(out C value)
    {
        return p.Get(out value);
    }

    public static void Release(C toRelease)
    {
        p.Release(toRelease);
    }
}

public readonly struct PooledObject<T>(T value, IObjectPool<T> pool) : IDisposable where T : class
{
    private readonly T v = value;

    private readonly IObjectPool<T> p = pool;

    public void Dispose()
    {
        p?.Release(v);
    }
}

public class ObjectPool<T> : IDisposable, IObjectPool<T> where T : class
{
    private readonly List<T> l;

    private readonly Func<T> make;

    private readonly Action<T> got;

    private readonly Action<T> back;

    private readonly Action<T> gone;

    private readonly int max;

    private readonly bool check;

    public int CountAll { get; private set; }

    public int CountActive => CountAll - CountInactive;

    public int CountInactive => l.Count;

    public ObjectPool(Func<T> createFunc, Action<T> actionOnGet = null, Action<T> actionOnRelease = null, Action<T> actionOnDestroy = null, bool collectionCheck = true, int defaultCapacity = 10, int maxSize = 10000)
    {
        make = createFunc ?? throw new ArgumentNullException("createFunc");
        if (maxSize <= 0)
        {
            throw new ArgumentException("Max Size must be greater than 0", "maxSize");
        }
        got = actionOnGet;
        back = actionOnRelease;
        gone = actionOnDestroy;
        check = collectionCheck;
        max = maxSize;
        l = new List<T>(defaultCapacity);
    }

    public T Get()
    {
        T val;
        if (l.Count == 0)
        {
            val = make();
            CountAll++;
        }
        else
        {
            List<T> list = l;
            val = list[list.Count - 1];
            l.RemoveAt(l.Count - 1);
        }
        got?.Invoke(val);
        return val;
    }

    public PooledObject<T> Get(out T v)
    {
        return new PooledObject<T>(v = Get(), this);
    }

    public void Release(T element)
    {
        if (check)
        {
            foreach (T item in l)
            {
                if (item == element)
                {
                    throw new InvalidOperationException("Trying to release an object that has already been released to the pool.");
                }
            }
        }
        back?.Invoke(element);
        if (l.Count < max)
        {
            l.Add(element);
            return;
        }
        CountAll--;
        gone?.Invoke(element);
    }

    public void Clear()
    {
        if (gone != null)
        {
            foreach (T item in l)
            {
                gone(item);
            }
        }
        l.Clear();
        CountAll = 0;
    }

    public void Dispose()
    {
        Clear();
    }
}

public class HashSetPool<T> : CollectionPool<HashSet<T>, T>
{
}

public class ListPool<T> : CollectionPool<List<T>, T>
{
}

public class DictionaryPool<K, V> : CollectionPool<Dictionary<K, V>, KeyValuePair<K, V>>
{
}

public class LinkedPool<T> : ObjectPool<T> where T : class
{
    public LinkedPool(Func<T> createFunc, Action<T> actionOnGet = null, Action<T> actionOnRelease = null, Action<T> actionOnDestroy = null, bool collectionCheck = true, int maxSize = 10000)
        : base(createFunc, actionOnGet, actionOnRelease, actionOnDestroy, collectionCheck, 10, maxSize)
    {
    }
}

public interface IObjectPool<T> where T : class
{
    int CountInactive { get; }

    T Get();

    PooledObject<T> Get(out T v);

    void Release(T element);

    void Clear();
}
