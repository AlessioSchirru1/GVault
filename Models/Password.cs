namespace GestionnaireAPI.Models;

public class Password
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string SiteName { get; set; } = string.Empty;
    public string Login { get; set; } = string.Empty;
    public string PasswordEncrypted { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}