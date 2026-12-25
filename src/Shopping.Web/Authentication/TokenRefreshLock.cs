namespace Shopping.Web.Authentication;

public sealed class TokenRefreshLock
{
    public SemaphoreSlim Semaphore { get; } = new(1, 1);
}
