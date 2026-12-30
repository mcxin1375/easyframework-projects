// Generator tests run without Unity. WindowAwaiter and the interfaces come from the actual package.
namespace EasyFramework;

public readonly record struct ETask<T>(Task<T> Result);

public sealed class ETaskCompletionSource<T>
{
    private readonly TaskCompletionSource<T> _source = new();
    public ETask<T> Task => new(_source.Task);
    public bool TrySetResult(T result) => _source.TrySetResult(result);
    public bool TrySetCanceled() => _source.TrySetCanceled();
}
