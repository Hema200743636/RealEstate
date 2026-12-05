namespace Makany.Web.Options;

/// <summary>
/// What the practice build shows on screen. <see cref="ShowAccounts"/> prints the demo account
/// list on the login page: on by default in Development, off everywhere else unless
/// Demo:ShowAccounts is set explicitly.
/// </summary>
public class DemoOptions
{
    public bool ShowAccounts { get; set; }
}
