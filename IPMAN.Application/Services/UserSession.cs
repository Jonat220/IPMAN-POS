using IPMAN.Domain.Entities;

namespace IPMAN.Application.Services;

public class UserSession
{
    public User? CurrentUser { get; set; }

    public bool IsAdministrator =>
        CurrentUser?.Role?.Name == "Administrator";

    public bool IsManager =>
        CurrentUser?.Role?.Name == "Manager";

    public bool IsCashier =>
        CurrentUser?.Role?.Name == "Cashier";
}