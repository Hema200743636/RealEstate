namespace Makany.Web.Resources;

/// <summary>
/// Validation texts used from the data annotations through
/// [ErrorMessageResourceType(typeof(ValidationMessages), ErrorMessageResourceName = nameof(...))].
/// They read the same .resx files as the rest of the UI, so the message follows the selected language.
/// </summary>
public static class ValidationMessages
{
    public static string PasswordsDoNotMatch => Strings.Get("The passwords do not match.");

    public static string PhoneNumberInvalid =>
        Strings.Get("Enter a valid phone number, for example +201001234567.");

    public static string RatingOutOfRange => Strings.Get("Choose a rating from 1 to 5 stars.");
}
