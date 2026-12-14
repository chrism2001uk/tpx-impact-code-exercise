namespace UrlShortener.Api.Exceptions;

public class InvalidAliasException(string? message) : ArgumentException(message)
{}
