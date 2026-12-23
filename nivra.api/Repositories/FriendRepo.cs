using backend.Interfaces;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Repositories
{
    public class FriendRepo : IFriendRepo
    {
        private readonly AppDbContext _context;

        public FriendRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Friendship?> GetByIdAsync(int friendshipId)
        {
            return await _context.Friendships.FirstOrDefaultAsync(f => f.Id == friendshipId);
        }

        public async Task<Friendship?> GetBetweenAsync(int userA, int userB)
        {
            return await _context.Friendships.FirstOrDefaultAsync(f =>
                (f.RequesterId == userA && f.AddresseeId == userB) ||
                (f.RequesterId == userB && f.AddresseeId == userA));
        }

        public async Task<List<FriendRow>> GetFriendsAsync(int userId)
        {
            return await _context.Friendships
                .AsNoTracking()
                .Where(f => f.Status == FriendStatus.Accepted &&
                            (f.RequesterId == userId || f.AddresseeId == userId))
                .Join(
                    _context.Users,
                    f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId,
                    u => u.Id,
                    (f, u) => new { Friendship = f, User = u })
                .OrderBy(row => row.User.Username)
                .Select(row => new FriendRow(row.Friendship.Id, row.User.Id, row.User.Username))
                .ToListAsync();
        }

        public async Task<List<FriendRow>> GetIncomingAsync(int userId)
        {
            return await _context.Friendships
                .AsNoTracking()
                .Where(f => f.Status == FriendStatus.Pending && f.AddresseeId == userId)
                .Join(
                    _context.Users,
                    f => f.RequesterId,
                    u => u.Id,
                    (f, u) => new { Friendship = f, User = u })
                .OrderBy(row => row.User.Username)
                .Select(row => new FriendRow(row.Friendship.Id, row.User.Id, row.User.Username))
                .ToListAsync();
        }

        public async Task<List<FriendRow>> GetOutgoingAsync(int userId)
        {
            return await _context.Friendships
                .AsNoTracking()
                .Where(f => f.Status == FriendStatus.Pending && f.RequesterId == userId)
                .Join(
                    _context.Users,
                    f => f.AddresseeId,
                    u => u.Id,
                    (f, u) => new { Friendship = f, User = u })
                .OrderBy(row => row.User.Username)
                .Select(row => new FriendRow(row.Friendship.Id, row.User.Id, row.User.Username))
                .ToListAsync();
        }

        // Returns false when the database refuses the row (for example the unique pair index
        // when two requests arrive at the same moment).
        public async Task<bool> AddAsync(Friendship friendship)
        {
            try
            {
                _context.Friendships.Add(friendship);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException)
            {
                _context.Entry(friendship).State = EntityState.Detached;
                return false;
            }
        }

        public async Task AcceptAsync(Friendship friendship)
        {
            friendship.Status = FriendStatus.Accepted;
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Friendship friendship)
        {
            _context.Friendships.Remove(friendship);
            await _context.SaveChangesAsync();
        }
    }
}