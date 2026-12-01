namespace MicroserviceStarter.SharedKernel;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
