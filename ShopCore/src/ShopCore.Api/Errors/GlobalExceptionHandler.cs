using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ShopCore.Application.Authentication.Exceptions;
using ShopCore.Application.Orders.Exceptions;
using ShopCore.Application.Common;
using ShopCore.Application.Reservations.Exceptions;
using DuplicateSkuException = ShopCore.Application.Products.Exceptions.DuplicateSkuException;
using InvalidEtagException = ShopCore.Application.Products.Exceptions.InvalidEtagException;
using PreconditionFailedException = ShopCore.Application.Products.Exceptions.PreconditionFailedException;
using PreconditionRequiredException = ShopCore.Application.Products.Exceptions.PreconditionRequiredException;
using ProductConcurrencyNotFoundException = ShopCore.Application.Products.Exceptions.ProductNotFoundException;
using ProductInUseException = ShopCore.Application.Products.Exceptions.ProductInUseException;

namespace ShopCore.Api.Errors;

internal sealed class GlobalExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = Map(exception);
        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "An unhandled exception occurred while processing the request.");

        var problemDetails = new ProblemDetails
        {
            Type = $"https://httpstatuses.io/{status}",
            Title = title,
            Status = status,
            Instance = httpContext.Request.Path
        };

        AddExtensions(problemDetails, exception);
        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = problemDetails, Exception = exception });
    }

    private static (int Status, string Title) Map(Exception exception)
    {
        return exception switch
        {
            InsufficientStockException => (StatusCodes.Status409Conflict, "Insufficient stock"),
            DuplicateEmailException => (StatusCodes.Status409Conflict, "Email already registered"),
            InvalidCredentialsException => (StatusCodes.Status401Unauthorized, "Invalid credentials"),
            IdempotencyConflictException => (StatusCodes.Status409Conflict, "Idempotency conflict"),
            IdempotencyRequestInProgressException => (StatusCodes.Status409Conflict, "Request already in progress"),
            IdempotencyKeyRequiredException => (StatusCodes.Status428PreconditionRequired, "Precondition required"),
            OrderNotFoundException => (StatusCodes.Status404NotFound, "Order not found"),
            OrderAccessDeniedException => (StatusCodes.Status403Forbidden, "Forbidden"),
            ReservationNotFoundException => (StatusCodes.Status404NotFound, "Reservation not found"),
            ReservationAccessDeniedException => (StatusCodes.Status403Forbidden, "Forbidden"),
            ReservationExpiredException or ReservationConflictException => (StatusCodes.Status409Conflict, "Reservation conflict"),
            InvalidCursorException => (StatusCodes.Status400BadRequest, "Invalid cursor"),
            DuplicateSkuException => (StatusCodes.Status409Conflict, "SKU already registered"),
            ProductInUseException => (StatusCodes.Status409Conflict, "Product is in use"),
            ProductNotFoundException or ProductConcurrencyNotFoundException => (StatusCodes.Status404NotFound, "Product not found"),
            PreconditionRequiredException => (StatusCodes.Status428PreconditionRequired, "Precondition required"),
            PreconditionFailedException => (StatusCodes.Status412PreconditionFailed, "Precondition failed"),
            InvalidEtagException => (StatusCodes.Status400BadRequest, "Invalid ETag"),
            OrderValidationException or ReservationValidationException or ArgumentException => (StatusCodes.Status422UnprocessableEntity, "Validation failed"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };
    }

    private static void AddExtensions(ProblemDetails problemDetails, Exception exception)
    {
        if (exception is InsufficientStockException insufficientStock)
        {
            problemDetails.Extensions["productId"] = insufficientStock.ProductId;
            problemDetails.Extensions["available"] = insufficientStock.Available;
        }

        if (problemDetails.Status == StatusCodes.Status422UnprocessableEntity)
            problemDetails.Extensions["errors"] = new Dictionary<string, string[]> { ["request"] = [exception.Message] };
    }
}
