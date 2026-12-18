using Microsoft.AspNetCore.Identity;
namespace FormBuilder.Data.Entities;
public sealed class AppUser : IdentityUser<int>
{
    public string FullName { get; set; } = "";
    public List<Form> Forms { get; set; } = new();
    public List<FormResponse> Responses { get; set; } = new();
}
