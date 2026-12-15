using The Household Au Pair.Models;

namespace The Household Au Pair.Services;

public class UserSessionService
{
    private static int? _persistedUserId;
    private UserAccount? _currentUser;

    public UserAccount? CurrentUser
    {
        get
        {
            if (_currentUser is not null)
            {
                return _currentUser;
            }

            if (_persistedUserId is not null)
            {
                var restored = UserAccount.RegisteredUsers
                    .FirstOrDefault(u => u.Id == _persistedUserId.Value);

                if (restored is not null)
                {
                    _currentUser = restored;
                    return _currentUser;
                }
            }

            return null;
        }
    }

    public bool IsLoggedIn => CurrentUser is not null;

    public string CurrentRole => CurrentUser?.Role ?? "Customer";

    public event Action? OnChange;

    public void Login(UserAccount user)
    {
        _currentUser = user;
        _persistedUserId = user.Id;
        OnChange?.Invoke();
    }

    public void Logout()
    {
        _currentUser = null;
        _persistedUserId = null;
        OnChange?.Invoke();
    }

    public void SyncCurrentUserFromDisk()
    {
        var activeId = _currentUser?.Id ?? _persistedUserId;
        if (activeId is null) return;

        UserAccount.ReloadFromDisk();
        var updated = UserAccount.RegisteredUsers.FirstOrDefault(u => u.Id == activeId.Value);
        if (updated is not null)
        {
            _currentUser = updated;
            _persistedUserId = updated.Id;
            OnChange?.Invoke();
        }
    }
}