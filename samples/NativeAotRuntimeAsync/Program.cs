// A NativeAOT-published console app whose async methods are compiled as runtime async.
// ILC gives each one a body symbol, and a separate Task-returning wrapper symbol when a
// caller needs the Task itself.
using System.Runtime.CompilerServices;

// Passing the Task on makes ILC emit the wrapper for SumAsync beside its body.
int[] sums = await Task.WhenAll(AsyncShapes.SumAsync(3), AsyncShapes.SumAsync(4));
Console.WriteLine(sums[0] + sums[1]);
await AsyncShapes.WriteAsync(1);
await AsyncShapes.WriteAsync("one");
Console.WriteLine(await AsyncShapes.EchoAsync(7));
Console.WriteLine(await AsyncShapes.EchoAsync("seven"));

AsyncBase shape = args.Length == 0 ? new AsyncDerived() : new AsyncBase();
Console.WriteLine(await shape.NameAsync());

/// <summary>
/// Exercises the correlation joins for runtime async methods: a unique method, overloads,
/// a generic with two instantiations, and a never-called method that ILC trims. Each member
/// is <see cref="MethodImplOptions.NoInlining"/> so it survives as a distinct native symbol.
/// </summary>
internal static class AsyncShapes
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static async Task<int> SumAsync(int count)
    {
        var total = 0;
        for (var i = 1; i <= count; i++)
        {
            await Task.Yield();
            total += i;
        }

        return total;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static async Task WriteAsync(int value)
    {
        await Task.Yield();
        Console.WriteLine(value);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static async Task WriteAsync(string value)
    {
        await Task.Yield();
        Console.WriteLine(value);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static async Task<T> EchoAsync<T>(T value)
    {
        await Task.Yield();
        return value;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static async Task NeverCalledAsync() => await Task.Yield();
}

/// <summary>A virtual runtime async method.</summary>
internal class AsyncBase
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public virtual async Task<string> NameAsync()
    {
        await Task.Yield();
        return "base";
    }
}

/// <summary>An override of a virtual runtime async method.</summary>
internal sealed class AsyncDerived : AsyncBase
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public override async Task<string> NameAsync()
    {
        await Task.Yield();
        return "derived";
    }
}
