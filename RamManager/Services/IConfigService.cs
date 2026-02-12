using RamManager.Models;

namespace RamManager.Services;

public interface IConfigService
{
    AppSettings Load();
    void Save(AppSettings settings);
}
