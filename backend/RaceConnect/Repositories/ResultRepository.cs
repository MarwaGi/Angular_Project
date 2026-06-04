using metiers;
using Microsoft.EntityFrameworkCore;
using RaceConnect.Data;

namespace RaceConnect.Repositories
{
    public class ResultRepository : IResultRepository
    {
        private readonly ApplicationDbContext context;

        public ResultRepository(ApplicationDbContext context)
        {
            this.context = context;
        }

        public async Task<IEnumerable<Result>> GetAllResultsAsync()
        {
            return await context.Results
                .AsNoTracking()
                .Include(r => r.User)
                .Include(r => r.Event)
                .OrderBy(r => r.Rank)
                .ToListAsync();
        }

        public async Task<Result?> GetResultByIdAsync(int id)
        {
            return await context.Results
                .Include(r => r.User)
                .Include(r => r.Event)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<IEnumerable<Result>> GetResultsByEventIdAsync(int eventId)
        {
            return await context.Results
                .AsNoTracking()
                .Include(r => r.User)
                .Where(r => r.EventId == eventId)
                .OrderBy(r => r.Rank)
                .ToListAsync();
        }

        public async Task<IEnumerable<Result>> GetResultsByUserIdAsync(string userId)
        {
            return await context.Results
                .AsNoTracking()
                .Include(r => r.Event)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.Event.DateTime)
                .ToListAsync();
        }

        public async Task<Result?> GetResultByUserAndEventAsync(string userId, int eventId)
        {
            return await context.Results
                .Include(r => r.Event)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r =>
                    r.UserId == userId &&
                    r.EventId == eventId);
        }

        public async Task<Result> CreateResultAsync(Result result)
        {
            await context.Results.AddAsync(result);
            await context.SaveChangesAsync();
            return result;
        }

        public async Task<bool> UpdateResultAsync(Result result)
        {
            context.Results.Update(result);
            return await context.SaveChangesAsync() > 0;
        }

        public async Task<bool> DeleteResultAsync(int id)
        {
            var result = await context.Results.FindAsync(id);
            if (result == null) return false;

            context.Results.Remove(result);
            return await context.SaveChangesAsync() > 0;
        }

        public async Task<bool> DeleteResultsByEventIdAsync(int eventId)
        {
            var results = await context.Results
                .Where(r => r.EventId == eventId)
                .ToListAsync();

            context.Results.RemoveRange(results);
            return await context.SaveChangesAsync() > 0;
        }

        public async Task<bool> ResultExistsAsync(int id)
        {
            return await context.Results.AnyAsync(r => r.Id == id);
        }

        public async Task<bool> HasResultsAsync(int eventId)
        {
            return await context.Results.AnyAsync(r => r.EventId == eventId);
        }
    }
}
