namespace ShopCore.Application.Reservations.Exceptions;

public sealed class ReservationNotFoundException(Guid reservationId) : Exception($"Reservation '{reservationId}' was not found.");
public sealed class ReservationAccessDeniedException() : Exception("The reservation belongs to another customer.");
public sealed class ReservationExpiredException() : Exception("The stock reservation has expired.");
public sealed class ReservationConflictException(string message) : Exception(message);
public sealed class ReservationValidationException(string message) : Exception(message);
