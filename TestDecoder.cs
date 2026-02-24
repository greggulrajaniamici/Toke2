using System;
using System.IdentityModel.Tokens.Jwt;

// Quick test to verify JWT decoding works
var token = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIiwibmFtZSI6IkpvaG4gRG9lIiwiaWF0IjoxNTE2MjM5MDIyfQ.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c";

try
{
    var handler = new JwtSecurityTokenHandler();
    if (handler.CanReadToken(token))
    {
        var jwtToken = handler.ReadJwtToken(token);
        Console.WriteLine("Token decoded successfully!");
        Console.WriteLine($"Algorithm: {jwtToken.Header["alg"]}");
        Console.WriteLine($"Payload keys: {string.Join(", ", jwtToken.Payload.Keys)}");
    }
    else
    {
        Console.WriteLine("Cannot read token");
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
    Console.WriteLine($"Stack trace: {ex.StackTrace}");
}

