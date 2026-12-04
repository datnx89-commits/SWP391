namespace ASM_System.Application.DTOs.Accounts;

public record AdminStats(int Users, int ActiveUsers, int PendingUsers,
    int Classes, int Assignments, int Groups);
