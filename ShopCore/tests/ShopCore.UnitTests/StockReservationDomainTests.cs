using ShopCore.Domain.Constants;
using ShopCore.Domain.Entities;

namespace ShopCore.UnitTests.Domain;

public sealed class StockReservationDomainTests
{
    [Fact]
    public void Confirm_ActiveReservation_AssignsOrderAndChangesStatus()
    {
        var now = DateTime.UtcNow;
        var reservation = Create(now);
        var orderId = Guid.NewGuid();

        reservation.Confirm(orderId);

        Assert.Equal(StockReservationStatuses.Confirmed, reservation.Status);
        Assert.Equal(orderId, reservation.ConfirmedOrderId);
    }

    [Fact]
    public void Expire_ActiveReservation_ChangesStatus()
    {
        var reservation = Create(DateTime.UtcNow);

        reservation.Expire();

        Assert.Equal(StockReservationStatuses.Expired, reservation.Status);
    }

    [Fact]
    public void Confirm_ExpiredReservation_IsRejected()
    {
        var reservation = Create(DateTime.UtcNow);
        reservation.Expire();

        Assert.Throws<InvalidOperationException>(() => reservation.Confirm(Guid.NewGuid()));
    }

    private static StockReservation Create(DateTime now)
        => new(
            Guid.NewGuid(),
            "reserve-key",
            new string('A', 64),
            [new StockReservationItem(Guid.NewGuid(), 2, 25m)],
            now,
            now.AddMinutes(15));
}
