namespace NewProject.Api.DTOs;

public class MessageResponse
{
    public string Message { get; set; } = "";
}
public class LoginResponse  
{
    public bool Success { get; set; } = true;
    public string Message { get; set; } = "Login successful.";
    public string Token { get; set; } = "";
    public string Name { get; set; } = "";
    public string Role { get; set; } = "Customer";
    public string? ProfileImage { get; set; }
}
