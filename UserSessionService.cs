using NestWatch.Models;

namespace NestWatch.Services;

public class UserSessionService
{
    public UserAccount? CurrentUser { get; private set; }

    public bool IsLoggedIn => CurrentUser is not null;

    public string CurrentRole => CurrentUser?.Role ?? "Customer";

    public event Action? OnChange;

    public void Login(UserAccount user)
    {
        CurrentUser = user;
        OnChange?.Invoke();
    }

    public void Logout()
    {
        CurrentUser = null;
        OnChange?.Invoke();
    }

    public void SyncCurrentUserFromDisk()
    {
        if (CurrentUser is null) return;
        UserAccount.ReloadFromDisk();
        var updated = UserAccount.RegisteredUsers.FirstOrDefault(u => u.Id == CurrentUser.Id);
        if (updated is not null)
        {
            CurrentUser = updated;
            OnChange?.Invoke();
        }
    }
}