using RecordingStudioSystem.Models;

namespace RecordingStudioSystem.Services;


public class CurrentUserService
{
    public User? User { get; private set; }
    public bool IsLoggedIn => User != null;

    public void SignIn(User user) => User = user;
    public void SignOut() => User = null;
}
