namespace RamManager.Services;

public interface IAutoCleanService : IDisposable
{
    void Start();
    void Stop();
    bool IsRunning { get; }
    List<string> ActionLog { get; }
}
