namespace VanBan.Entities;

public sealed class OrganizationalUnit
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public bool IsDeleted { get; set; }
}
