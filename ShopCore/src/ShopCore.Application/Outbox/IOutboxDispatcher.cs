namespace ShopCore.Application.Outbox;

public interface IOutboxDispatcher
{
    Task<bool> DispatchNextAsync(CancellationToken cancellationToken = default);
}
