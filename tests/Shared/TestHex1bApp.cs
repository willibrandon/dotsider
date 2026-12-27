using Hex1b;
using Hex1b.Widgets;
using System.Reflection;

/// <summary>
/// Creates <see cref="Hex1bApp"/> instances for tests that drive an app directly.
/// </summary>
/// <remarks>
/// Hex1b creates apps only through its terminal builder, which delays construction until the
/// terminal runs. State tests need an app that never runs, and view tests supply their own
/// workload adapter, so this calls the same constructor that the builder uses.
/// Product code goes through <c>DotsiderTerminal</c>, which has its own tests.
/// </remarks>
internal static class TestHex1bApp
{
    private static readonly ConstructorInfo s_constructor = typeof(Hex1bApp).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic,
        [typeof(Func<RootContext, Task<Hex1bWidget>>), typeof(Hex1bAppOptions)])
        ?? throw new MissingMethodException(typeof(Hex1bApp).FullName, ".ctor");

    /// <summary>Creates an app with an asynchronous root component.</summary>
    /// <param name="builder">Builds the root widget for each frame.</param>
    /// <param name="options">The app options, including the workload adapter.</param>
    /// <returns>The app, which the caller owns.</returns>
    internal static Hex1bApp Create(Func<RootContext, Task<Hex1bWidget>> builder, Hex1bAppOptions options) =>
        Construct(builder, options);

    /// <summary>Creates an app with a synchronous root component.</summary>
    /// <param name="builder">Builds the root widget for each frame.</param>
    /// <param name="options">The app options, including the workload adapter.</param>
    /// <returns>The app, which the caller owns.</returns>
    internal static Hex1bApp Create(Func<RootContext, Hex1bWidget> builder, Hex1bAppOptions options) =>
        Construct(context => Task.FromResult(builder(context)), options);

    private static Hex1bApp Construct(Func<RootContext, Task<Hex1bWidget>> builder, Hex1bAppOptions options) =>
        (Hex1bApp)s_constructor.Invoke(BindingFlags.DoNotWrapExceptions, binder: null, [builder, options], culture: null);
}
