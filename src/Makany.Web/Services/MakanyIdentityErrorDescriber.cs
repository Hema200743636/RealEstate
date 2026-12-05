using Microsoft.AspNetCore.Identity;
using Makany.Web.Resources;

namespace Makany.Web.Services;

/// <summary>
/// Identity errors in the language selected in the interface (sign-in, register, change password,
/// admin user forms). The texts live in Resources/SharedResource.resx / SharedResource.ar.resx.
/// </summary>
public class MakanyIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() =>
        new() { Code = nameof(DefaultError), Description = Strings.Get("An unknown failure has occurred.") };

    public override IdentityError ConcurrencyFailure() =>
        new() { Code = nameof(ConcurrencyFailure), Description = Strings.Get("Optimistic concurrency failure, the object has been modified.") };

    public override IdentityError PasswordMismatch() =>
        new() { Code = nameof(PasswordMismatch), Description = Strings.Get("The password is incorrect.") };

    public override IdentityError InvalidToken() =>
        new() { Code = nameof(InvalidToken), Description = Strings.Get("The link is invalid or has expired.") };

    public override IdentityError LoginAlreadyAssociated() =>
        new() { Code = nameof(LoginAlreadyAssociated), Description = Strings.Get("An account with this sign-in already exists.") };

    public override IdentityError InvalidUserName(string? userName) =>
        new() { Code = nameof(InvalidUserName), Description = Strings.Format("The user name '{0}' is not valid.", userName) };

    public override IdentityError InvalidEmail(string? email) =>
        new() { Code = nameof(InvalidEmail), Description = Strings.Format("The email '{0}' is not valid.", email) };

    public override IdentityError DuplicateUserName(string userName) =>
        new() { Code = nameof(DuplicateUserName), Description = Strings.Format("The user name '{0}' is already taken.", userName) };

    public override IdentityError DuplicateEmail(string email) =>
        new() { Code = nameof(DuplicateEmail), Description = Strings.Format("The email '{0}' is already registered.", email) };

    public override IdentityError InvalidRoleName(string? role) =>
        new() { Code = nameof(InvalidRoleName), Description = Strings.Format("The role '{0}' is not valid.", role) };

    public override IdentityError DuplicateRoleName(string role) =>
        new() { Code = nameof(DuplicateRoleName), Description = Strings.Format("The role '{0}' already exists.", role) };

    public override IdentityError UserAlreadyHasPassword() =>
        new() { Code = nameof(UserAlreadyHasPassword), Description = Strings.Get("The account already has a password.") };

    public override IdentityError UserLockoutNotEnabled() =>
        new() { Code = nameof(UserLockoutNotEnabled), Description = Strings.Get("Lockout is not enabled for this account.") };

    public override IdentityError UserAlreadyInRole(string role) =>
        new() { Code = nameof(UserAlreadyInRole), Description = Strings.Format("The account already has the role '{0}'.", role) };

    public override IdentityError UserNotInRole(string role) =>
        new() { Code = nameof(UserNotInRole), Description = Strings.Format("The account does not have the role '{0}'.", role) };

    public override IdentityError PasswordTooShort(int length) =>
        new() { Code = nameof(PasswordTooShort), Description = Strings.Format("The password must be at least {0} characters long.", length) };

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        new() { Code = nameof(PasswordRequiresNonAlphanumeric), Description = Strings.Get("The password must contain at least one symbol.") };

    public override IdentityError PasswordRequiresDigit() =>
        new() { Code = nameof(PasswordRequiresDigit), Description = Strings.Get("The password must contain at least one number.") };

    public override IdentityError PasswordRequiresLower() =>
        new() { Code = nameof(PasswordRequiresLower), Description = Strings.Get("The password must contain at least one lowercase letter.") };

    public override IdentityError PasswordRequiresUpper() =>
        new() { Code = nameof(PasswordRequiresUpper), Description = Strings.Get("The password must contain at least one uppercase letter.") };

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        new() { Code = nameof(PasswordRequiresUniqueChars), Description = Strings.Format("The password must contain at least {0} different characters.", uniqueChars) };
}
