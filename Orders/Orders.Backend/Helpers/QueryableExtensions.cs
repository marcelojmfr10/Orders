using Orders.Shared.DTOs;

namespace Orders.Backend.Helpers
{
    public static class QueryableExtensions
    {
        public static IQueryable<T> Paginate<T>(this IQueryable<T> queryable, PaginationDTO pagination)
        {
            var skip = (int)Math.Min((long)(pagination.Page - 1) * pagination.RecordsNumber, int.MaxValue);
            return queryable.Skip(skip).Take(pagination.RecordsNumber); // skip: cuántos te vas a soltar, take: cuántos te vas a traer
        }
    }
}
