using backend.Models;

namespace backend.Interfaces;

public interface ISkinService
{
    Task<IEnumerable<Skin>> GetSkinsAsync();
    Task<Skin?> GetSkinByIdAsync(int id);
    Task<Skin> CreateSkinAsync(Skin skin);
    Task<Skin?> UpdateSkinAsync(int id, Skin skin);
    Task<bool> DeleteSkinAsync(int id);
    Task<string> GetEquippedSkinNameAsync(long id);
}
