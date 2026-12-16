using System.Text.RegularExpressions;

namespace Template.Model.ValueObjects;

public partial record UserIdentifier
{
    [GeneratedRegex(@"^[a-zA-Z0-9]{1,100}$")]
    private static partial Regex ValidationRegex();

    public string Identifier { get; private set;  }

    public UserIdentifier(string id)
    {
        Identifier = id.ToLowerInvariant();
    }

    public static string ValidationMessage =>
       "UserIdentifier must be 1-100 ASCII letters/digits or a valid email address no longer than 254 characters.";

    public static bool IsValid(UserIdentifier userId)
    {
        if (userId?.Identifier == null)
            return false;

        return ValidationRegex().IsMatch(userId.Identifier)
            || Email.IsValid(new Email(userId.Identifier));
    }
}
