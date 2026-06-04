using metiers;

namespace RaceConnect.Repositories
{
    public interface IResultRepository
    {
        Task<IEnumerable<Result>> GetAllResultsAsync();
        Task<Result?> GetResultByIdAsync(int id);
        Task<IEnumerable<Result>> GetResultsByEventIdAsync(int eventId);
        Task<IEnumerable<Result>> GetResultsByUserIdAsync(string userId);
        Task<Result?> GetResultByUserAndEventAsync(string userId, int eventId);

        Task<Result> CreateResultAsync(Result result);
        Task<bool> UpdateResultAsync(Result result);
        Task<bool> DeleteResultAsync(int id);
        Task<bool> DeleteResultsByEventIdAsync(int eventId);

        Task<bool> ResultExistsAsync(int id);
        Task<bool> HasResultsAsync(int eventId);
    }


}