namespace ShopCore.Application.Authentication.Exceptions;

public sealed class DuplicateEmailException() : Exception("The email is already registered.");
