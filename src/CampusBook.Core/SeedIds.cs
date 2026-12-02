namespace CampusBook.Core;

/// <summary>
/// Fixed ids shared by the API seed data (sample bookings) and the MVC Identity seed (users),
/// so the sample bookings point at real users.
/// </summary>
public static class SeedIds
{
    public const string AdminUserId   = "8e445865-a24d-4543-a6c6-9443d048cdb9";
    public const string Member1UserId = "9e224968-33e4-4652-b7b7-8f1b4d4e1a01";
    public const string Member2UserId = "9e224968-33e4-4652-b7b7-8f1b4d4e1a02";
    public const string Member3UserId = "9e224968-33e4-4652-b7b7-8f1b4d4e1a03";
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Member = "Member";
}
