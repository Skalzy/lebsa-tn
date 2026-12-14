namespace Lebsa.Core;

/// <summary>
/// Base class of the errors the shop reports to a person: wrong input, something missing,
/// or a stock problem. The website turns each kind into an HTTP status; the console tool prints the message.
/// </summary>
public class ShopException : Exception
{
    public ShopException(string message) : base(message) { }
}

/// <summary>The input is missing or wrong (the website answers 400).</summary>
public class InvalidInputException : ShopException
{
    public InvalidInputException(string message) : base(message) { }
}

/// <summary>The order or product does not exist (404).</summary>
public class NotFoundException : ShopException
{
    public NotFoundException(string message) : base(message) { }
}

/// <summary>Not enough stock, or the stock changed in the meantime (409).</summary>
public class ConflictException : ShopException
{
    public ConflictException(string message) : base(message) { }
}
