using TaskFlow.Application.Abstractions;

namespace TaskFlow.Infrastructure.Security;

public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
