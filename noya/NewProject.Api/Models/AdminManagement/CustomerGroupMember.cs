namespace NewProject.Api.Models.AdminManagement;

public class CustomerGroupMember
{
    public int Id { get; set; }

    public int CustomerGroupId { get; set; }

    public int UserId { get; set; }

    public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;
}
