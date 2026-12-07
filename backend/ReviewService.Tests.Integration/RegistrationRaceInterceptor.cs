using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ReviewService.Tests.Integration;

public sealed class RegistrationRaceInterceptor : SaveChangesInterceptor
{
    private Func<CancellationToken, Task>? _onNextSave;

    public void OnNextSave(Func<CancellationToken, Task> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);

        if (Interlocked.CompareExchange(ref _onNextSave, callback, null) is not null)
            throw new InvalidOperationException("A registration race is already armed.");
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var callback = Interlocked.Exchange(ref _onNextSave, null);
        if (callback is not null)
            await callback(cancellationToken);

        return result;
    }
}
