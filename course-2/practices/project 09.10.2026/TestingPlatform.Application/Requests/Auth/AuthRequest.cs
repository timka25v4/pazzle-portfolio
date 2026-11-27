using System.ComponentModel.DataAnnotations;

namespace TestingPlatform.Application.Requests.Auth;

public class AuthRequest
{
    [Required]
    public string Login { get; set; }

    [Required]
    public string Password { get; set; }
}
