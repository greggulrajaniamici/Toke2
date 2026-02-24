using System.IdentityModel.Tokens.Jwt;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Toke2;

public class JwtDecoder
{
    public static DecodedToken? DecodeToken(string token)
    {
        try
        {
            token = token.Trim();
            var handler = new JwtSecurityTokenHandler();
            
            if (!handler.CanReadToken(token))
                return null;

            var jwtToken = handler.ReadJwtToken(token);
            
            var header = FormatJsonString(jwtToken.Header.SerializeToJson());
            var payload = FormatJsonString(jwtToken.Payload.SerializeToJson());
            var signature = jwtToken.RawSignature;

            return new DecodedToken
            {
                Header = header,
                Payload = payload,
                Signature = signature
            };
        }
        catch
        {
            return null;
        }
    }

    public static string FormatJsonString(string json)
    {
        try
        {
            var parsedJson = JToken.Parse(json);
            return parsedJson.ToString(Formatting.Indented);
        }
        catch
        {
            return json;
        }
    }

    private static string FormatJson(string json)
    {
        return FormatJsonString(json);
    }
}

public class DecodedToken
{
    public string Header { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
}

