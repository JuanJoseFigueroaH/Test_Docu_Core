namespace DocuCore.Api.Configuration;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = "DocuCore_DevOnly_Secret_Key_Min32Chars!";

    public string Issuer { get; set; } = "DocuCore";
    public string Audience { get; set; } = "DocuCore.Api";

    public int ExpirationMinutes { get; set; } = 480;
}
