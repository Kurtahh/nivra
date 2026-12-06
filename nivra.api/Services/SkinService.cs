using backend.Interfaces;
using backend.Models;

namespace backend.Services;

public class SkinService : ISkinService
{
    private readonly IShopRepository<Skin> _repository;
    private readonly IShopRepository<Order> _orderRepository;

    public SkinService(IShopRepository<Skin> repository, IShopRepository<Order> orderRepository)
    {
        _repository = repository;
        _orderRepository = orderRepository;
    }

    public async Task<IEnumerable<Skin>> GetSkinsAsync()
    {
        return await _repository.GetAllItemsAsync();
    }

    public async Task<Skin?> GetSkinByIdAsync(int id)
    {
        return await _repository.GetByIdNullableAsync(id);
    }

    public async Task<Skin> CreateSkinAsync(Skin skin)
    {
        ValidateSkin(skin);

        skin.Id = 0;
        await _repository.AddAsync(skin);

        return skin;
    }

    public async Task<Skin?> UpdateSkinAsync(int id, Skin skin)
    {
        ValidateSkin(skin);

        var existingSkin = await _repository.GetByIdNullableAsync(id);
        if (existingSkin == null)
        {
            return null;
        }

        existingSkin.Name = skin.Name;
        existingSkin.Price = skin.Price;

        await _repository.UpdateAsync(existingSkin);

        return existingSkin;
    }

    public async Task<bool> DeleteSkinAsync(int id)
    {
        var existingSkin = await _repository.GetByIdNullableAsync(id);
        if (existingSkin == null)
        {
            return false;
        }

        await _repository.DeleteAsync(existingSkin);

        return true;
    }

    private static void ValidateSkin(Skin skin)
    {
        if (string.IsNullOrWhiteSpace(skin.Name))
        {
            throw new ArgumentException("Skin name cannot be empty.");
        }

        if (skin.Price < 0)
        {
            throw new ArgumentException("Skin price cannot be negative.");
        }
    }

    public async Task<string> GetEquippedSkinNameAsync(long id)
    {
        Order? latestEquip = await _orderRepository.GetByPrefixAsync($"equip:{id}:");
        int skinId;
        if (latestEquip is not null)
        {
            int indexOfLastColon = latestEquip.Name.LastIndexOf(':');
            string textSkinId = latestEquip.Name.Substring(indexOfLastColon + 1);
            skinId = int.Parse(textSkinId);
        }
        else
        {
            skinId = 3; // default skin
        }

        var skin = await _repository.GetByIdAsync(skinId);
        return skin.Name;
    }
}
