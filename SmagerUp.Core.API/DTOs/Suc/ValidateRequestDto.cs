namespace SmagerUp.Core.API.DTOs.Suc;

public class ValidateRequestDto
{
    public Guid ClientId { get; set; }
    public string Key { get; set; } = string.Empty;
}

public class SucUserValidateRequestDto
{
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}