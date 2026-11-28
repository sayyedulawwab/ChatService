using System.Globalization;

namespace ChatService.Infrastructure.Auth;
public class PasswordHashData
{
    public int Iterations { get; set; }
    public string Salt { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;

    public override string ToString()
    {
        // Format as Iterations:Salt:Hash
        return $"{Iterations}:{Salt}:{Hash}";
    }

    public static PasswordHashData Parse(string storedPasswordHash)
    {
        // Split format Iterations:Salt:Hash and populate properties
        var parts = storedPasswordHash.Split(':');
        return new PasswordHashData
        {
            Iterations = int.Parse(parts[0], CultureInfo.InvariantCulture),
            Salt = parts[1],
            Hash = parts[2]
        };
    }
}
