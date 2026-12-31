using Orders.Shared.DTOs;
using Orders.Shared.Entities;
using Orders.Shared.Responses;

namespace Orders.Backend.Repositories.Interfaces
{
    public interface ITemporalOrdersRepository
    {
        Task<ActionResponse<TemporalOrder>> GetAsync(string email, int id);
        Task<ActionResponse<TemporalOrder>> PutFullAsync(string email, TemporalOrderDTO temporalOrderDTO);
        Task<ActionResponse<TemporalOrderDTO>> AddFullAsync(string email, TemporalOrderDTO temporalOrderDTO);
        Task<ActionResponse<IEnumerable<TemporalOrder>>> GetAsync(string email);
        Task<ActionResponse<int>> GetCountAsync(string email);
        Task<ActionResponse<TemporalOrder>> DeleteAsync(string email, int id);
    }
}
