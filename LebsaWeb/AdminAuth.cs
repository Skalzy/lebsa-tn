using System.Security.Cryptography;
using System.Text;

namespace LebsaWeb;

/// <summary>The admin password (set with LEBSA_ADMIN_PASSWORD; "admin123" if you do not).</summary>
public record AdminOptions(string Password)
{
    public bool IsDefault => Password == "admin123";
}

/// <summary>Protects every /api/admin/... address: the request must carry the right password.</summary>
public class AdminAuthFilter : IEndpointFilter
{
    private readonly AdminOptions _options;

    public AdminAuthFilter(AdminOptions options)
    {
        _options = options;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var sent = context.HttpContext.Request.Headers["X-Admin-Password"].ToString();

        // compared in constant time, so the time taken does not give the password away
        var correct = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(sent), Encoding.UTF8.GetBytes(_options.Password));

        if (!correct)
            return Results.Json(new ErrorDto("Wrong password."), statusCode: StatusCodes.Status401Unauthorized);

        return await next(context);
    }
}
