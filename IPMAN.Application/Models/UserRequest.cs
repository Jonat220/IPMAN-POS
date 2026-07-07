namespace IPMAN.Application.Models;

public class UserRequest
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public int RoleId { get; set; }

    public bool IsActive { get; set; } = true;
}