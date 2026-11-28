namespace VanBan.Repositories;

public interface ILoginThrottleRepository
{
    bool TryCharge(string keyHash, int limit, int minutes);
}
